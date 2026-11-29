using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Musoq.Converter.Build;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.CodeGeneration;
using Musoq.Evaluator.IR.Optimization;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Converter;

/// <summary>Stores syntax preparation before datasource metadata or runtime inputs are read.</summary>
internal static class SemanticTemplateCache
{
    private const int MaximumEntries = 64;
    private const int MaximumRetainedTextCharacters = 1_000_000;
    private const int MaximumEstimatedRetainedBytes = 16 * 1024 * 1024;
    private static readonly ConcurrentDictionary<SemanticTemplateCacheKey, SemanticTemplateCachePublication> Entries =
        new();
    private static readonly Queue<SemanticTemplateCachePublication> InsertionOrder = new();
    private static readonly object MutationGate = new();
    private static int _retainedTextCharacters;
    private static int _estimatedRetainedBytes;

    internal static SemanticTemplateCacheKey? CreateKey(string script, TransformPipelineContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        return
            !Debugger.IsAttached
            && context.CompilationPurpose
                is CompilationPurpose.Execution
                    or CompilationPurpose.ArtifactValidation
                    or CompilationPurpose.PortableArtifactPackaging
            && context.ExecutionTarget == ExecutionTargetIds.CSharpClr
            && context.QueryResultMode == QueryResultMode.Table
            && context.OutputType is null
            && !context.EmitPdb
            && context.InterpreterSourceCode is null
            && context.SchemaRegistry is not { Count: > 0 }
            && context.CreateBuildMetadataAndInferTypesVisitor is null
            && script.Length <= MaximumRetainedTextCharacters
            ? new SemanticTemplateCacheKey(script, ParsedQueryTemplateCache.DefaultParserContract)
            : null;
    }

    internal static bool TryGet(
        SemanticTemplateCacheKey key,
        CancellationToken cancellationToken,
        out SemanticPreparation preparation
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Entries.TryGetValue(key, out var entry))
        {
            preparation = null!;
            return false;
        }

        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.template-clone"))
            preparation = entry.Materialize();
        cancellationToken.ThrowIfCancellationRequested();
        return true;
    }

    internal static SemanticTemplateCachePublication? PreparePublication(
        SemanticTemplateCacheKey key,
        SemanticPreparation preparation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var estimatedBytes =
            key.Script.Length * sizeof(char)
            + EstimateTreeBytes(preparation.NormalizedRoot, cancellationToken)
            + preparation.RawColumns.Sum(static columns =>
                64L
                + columns.Key.Length * sizeof(char)
                + columns.Value.Sum(static value => 32L + value.Length * sizeof(char))
            )
            + preparation.Trace.Entries.Sum(static entry =>
                64L + (entry.PassName.Length + entry.Outcome.Length + entry.Reason.Length) * sizeof(char)
            )
            + 1024;
        if (estimatedBytes > MaximumEstimatedRetainedBytes)
            return null;

        try
        {
            var publication = new SemanticTemplateCachePublication(key, preparation, (int)estimatedBytes);
            cancellationToken.ThrowIfCancellationRequested();
            return publication;
        }
        catch (Exception exception)
            when (exception is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return null;
        }
    }

    internal static void Commit(SemanticTemplateCachePublication publication, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (MutationGate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Entries.ContainsKey(publication.Key))
                return;

            publication.RequiredColumns.Seal();
            if (publication.EstimatedBytes > MaximumEstimatedRetainedBytes)
                return;

            while (
                Entries.Count >= MaximumEntries
                || _retainedTextCharacters + publication.Key.Script.Length > MaximumRetainedTextCharacters
                || _estimatedRetainedBytes + publication.EstimatedBytes > MaximumEstimatedRetainedBytes
            )
            {
                var evicted = InsertionOrder.Dequeue();
                Entries.TryRemove(evicted.Key, out _);
                _retainedTextCharacters -= evicted.Key.Script.Length;
                _estimatedRetainedBytes -= evicted.EstimatedBytes;
            }

            Entries[publication.Key] = publication;
            InsertionOrder.Enqueue(publication);
            _retainedTextCharacters += publication.Key.Script.Length;
            _estimatedRetainedBytes += publication.EstimatedBytes;
        }
    }

    internal static SemanticTemplateCacheSnapshot Snapshot
    {
        get
        {
            lock (MutationGate)
                return new SemanticTemplateCacheSnapshot(
                    Entries.Count,
                    _retainedTextCharacters,
                    _estimatedRetainedBytes
                );
        }
    }

    internal static void Clear()
    {
        lock (MutationGate)
        {
            Entries.Clear();
            InsertionOrder.Clear();
            _retainedTextCharacters = 0;
            _estimatedRetainedBytes = 0;
        }
    }

    private static long EstimateTreeBytes(Node node, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bytes = 256L;
        foreach (var child in ParserNodeChildTraversal.EnumerateChildren(node))
        {
            bytes += EstimateTreeBytes(child, cancellationToken);
            if (bytes > MaximumEstimatedRetainedBytes)
                break;
        }

        return bytes;
    }
}

internal sealed class SemanticTemplateCachePublication
{
    private readonly RootNode _normalizedRoot;
    private readonly IReadOnlyDictionary<string, string[]> _rawColumns;
    private readonly OptimizationTraceEntry[] _trace;
    private readonly int _syntaxBytes;

    public SemanticTemplateCachePublication(
        SemanticTemplateCacheKey key,
        SemanticPreparation preparation,
        int estimatedBytes
    )
    {
        Key = key;
        _syntaxBytes = estimatedBytes;
        _normalizedRoot = ParsedQueryTemplateCache.CloneForCompilation(preparation.NormalizedRoot);
        _rawColumns = CopyRawColumns(preparation.RawColumns);
        _trace = preparation.Trace.Entries.ToArray();
    }

    public SemanticTemplateCacheKey Key { get; }

    public int EstimatedBytes => _syntaxBytes + RequiredColumns.EstimatedBytes;

    public RequiredColumnUsageTemplate RequiredColumns { get; } = new();

    public SemanticPreparation Materialize()
    {
        var trace = new OptimizationTrace();
        foreach (var entry in _trace)
            trace.Add(entry);

        return new SemanticPreparation(
            ParsedQueryTemplateCache.CloneForCompilation(_normalizedRoot),
            CopyRawColumns(_rawColumns),
            trace,
            RequiredColumns
        );
    }

    private static IReadOnlyDictionary<string, string[]> CopyRawColumns(
        IReadOnlyDictionary<string, string[]> columns
    ) =>
        new ReadOnlyDictionary<string, string[]>(
            columns.ToDictionary(static pair => pair.Key, static pair => pair.Value.ToArray(), StringComparer.Ordinal)
        );
}

internal sealed record SemanticPreparation(
    RootNode NormalizedRoot,
    IReadOnlyDictionary<string, string[]> RawColumns,
    OptimizationTrace Trace,
    RequiredColumnUsageTemplate? RequiredColumns = null
);

internal readonly record struct SemanticTemplateCacheKey(string Script, string ParserContract);

internal readonly record struct SemanticTemplateCacheSnapshot(
    int Count,
    int RetainedTextCharacters,
    int EstimatedRetainedBytes
);
