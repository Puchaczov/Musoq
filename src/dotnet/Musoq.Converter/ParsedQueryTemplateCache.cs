using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Musoq.Evaluator.Visitors;
using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Converter;

internal static class ParsedQueryTemplateCache
{
    internal const string DefaultParserContract = "compose-all/skip-whitespace/diagnostics-v2";

    private const int MaximumEntries = 256;
    private const int MaximumRetainedTextCharacters = 4_000_000;
    private static readonly ConcurrentDictionary<CacheKey, Lazy<CacheEntry>> Entries = new();
    private static readonly object EvictionGate = new();
    private static readonly Queue<QueueItem> InsertionOrder = new();
    private static long _hits;
    private static long _misses;
    private static int _retainedTextCharacters;

    internal static ParsedQueryTemplateCacheSnapshot Snapshot
    {
        get
        {
            lock (EvictionGate)
            {
                return new ParsedQueryTemplateCacheSnapshot(
                    Entries.Count,
                    _retainedTextCharacters,
                    Interlocked.Read(ref _hits),
                    Interlocked.Read(ref _misses)
                );
            }
        }
    }

    internal static RootNode GetOrAdd(
        string script,
        string parserContract,
        Func<RootNode> factory,
        Action? incompleteEntrySelected = null
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        return GetOrAddTemplate(
            script,
            parserContract,
            () => new ParsedQueryTemplate(factory(), ImmutableArray<Diagnostic>.Empty),
            incompleteEntrySelected
        ).Root;
    }

    internal static ParsedQueryTemplate GetOrAddWithDiagnostics(
        string script,
        string parserContract,
        Func<ParsedQueryTemplate> factory,
        Action? incompleteEntrySelected = null
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        return GetOrAddTemplate(script, parserContract, factory, incompleteEntrySelected);
    }

    private static ParsedQueryTemplate GetOrAddTemplate(
        string script,
        string parserContract,
        Func<ParsedQueryTemplate> factory,
        Action? incompleteEntrySelected
    )
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(parserContract);
        ArgumentNullException.ThrowIfNull(factory);

        if (script.Length > MaximumRetainedTextCharacters)
            return factory();

        var key = new CacheKey(script, parserContract);
        if (Entries.TryGetValue(key, out var existing))
        {
            return ReadExistingEntry(existing, incompleteEntrySelected);
        }

        var candidate = new Lazy<CacheEntry>(
            () =>
            {
                var template = factory();
                return new CacheEntry(template.Root, template.Diagnostics);
            },
            LazyThreadSafetyMode.ExecutionAndPublication
        );
        var winner = Entries.GetOrAdd(key, candidate);
        if (!ReferenceEquals(candidate, winner))
        {
            return ReadExistingEntry(winner, incompleteEntrySelected);
        }

        Interlocked.Increment(ref _misses);
        try
        {
            _ = winner.Value;
            Publish(key, winner);
            return CloneTemplate(winner.Value);
        }
        catch
        {
            Remove(key, winner);
            throw;
        }
    }

    private static ParsedQueryTemplate ReadExistingEntry(Lazy<CacheEntry> entry, Action? incompleteEntrySelected)
    {
        Interlocked.Increment(ref _hits);
        if (incompleteEntrySelected is not null && !entry.IsValueCreated)
            incompleteEntrySelected();
        return CloneTemplate(entry.Value);
    }

    internal static RootNode GetOrAdd(string script, Func<RootNode> factory, Action? incompleteEntrySelected = null) =>
        GetOrAdd(script, DefaultParserContract, factory, incompleteEntrySelected);

    internal static void Clear()
    {
        lock (EvictionGate)
        {
            Entries.Clear();
            InsertionOrder.Clear();
            _retainedTextCharacters = 0;
            Interlocked.Exchange(ref _hits, 0);
            Interlocked.Exchange(ref _misses, 0);
        }
    }

    private static void Publish(CacheKey key, Lazy<CacheEntry> value)
    {
        lock (EvictionGate)
        {
            if (!Entries.TryGetValue(key, out var current) || !ReferenceEquals(current, value))
                return;

            InsertionOrder.Enqueue(new QueueItem(key, value));
            _retainedTextCharacters += key.Script.Length;
            TrimToBounds();
        }
    }

    private static void TrimToBounds()
    {
        while (Entries.Count > MaximumEntries || _retainedTextCharacters > MaximumRetainedTextCharacters)
        {
            if (InsertionOrder.Count == 0)
                return;

            var item = InsertionOrder.Dequeue();
            if (!Entries.TryGetValue(item.Key, out var current) || !ReferenceEquals(current, item.Value))
                continue;

            RemoveEntry(item.Key, item.Value);
        }
    }

    private static void Remove(CacheKey key, Lazy<CacheEntry> value)
    {
        lock (EvictionGate)
            RemoveEntry(key, value);
    }

    private static void RemoveEntry(CacheKey key, Lazy<CacheEntry> value)
    {
        if (
            !((ICollection<KeyValuePair<CacheKey, Lazy<CacheEntry>>>)Entries).Remove(
                new KeyValuePair<CacheKey, Lazy<CacheEntry>>(key, value)
            )
        )
            return;

        _retainedTextCharacters = Math.Max(0, _retainedTextCharacters - key.Script.Length);
    }

    internal static RootNode CloneForCompilation(RootNode root)
    {
        var visitor = new CompilationSyntaxCloneVisitor();
        root.Accept(new CompilationSyntaxCloneTraversal(visitor));
        return visitor.Root;
    }

    private sealed class CompilationSyntaxCloneTraversal(CompilationSyntaxCloneVisitor visitor)
        : CloneTraverseVisitor(visitor)
    {
        public override void Visit(WindowFunctionNode node)
        {
            node.FunctionCall.Accept(this);
            node.WindowSpecification?.Accept(this);
            node.Accept(Visitor);
        }
    }

    private sealed class CompilationSyntaxCloneVisitor : CloneQueryVisitor
    {
        public override void Visit(WindowFunctionNode node)
        {
            var copy = SubqueryWindowCloner.Clone(node, Nodes);
            if (node.ReturnType is { } returnType)
                copy.SetReturnType(returnType);
            Nodes.Push(copy);
        }
    }

    private static ParsedQueryTemplate CloneTemplate(CacheEntry entry)
    {
        return new ParsedQueryTemplate(CloneForCompilation(entry.Root), entry.Diagnostics);
    }

    private readonly record struct CacheKey(string Script, string ParserContract);

    private readonly record struct QueueItem(CacheKey Key, Lazy<CacheEntry> Value);

    private sealed record CacheEntry(RootNode Root, ImmutableArray<Diagnostic> Diagnostics);
}

internal sealed record ParsedQueryTemplate(RootNode Root, ImmutableArray<Diagnostic> Diagnostics);

internal readonly record struct ParsedQueryTemplateCacheSnapshot(
    int Count,
    int RetainedTextCharacters,
    long Hits,
    long Misses
);
