using System.Threading;
using Musoq.Runtime.Diagnostics;

namespace Musoq.Converter;

internal sealed class CompilationTrace : IDisposable
{
    private static readonly AsyncLocal<CompilationTrace?> Current = new();
    private readonly CompilationTrace? _parent = Current.Value;
    private readonly Guid _id = Guid.NewGuid();
    private string _cache = "bypass";
    private string _outcome = "failed";
    private bool _finished;

    private CompilationTrace(string kind)
    {
        Current.Value = this;
        using var activity = new QueryEvents.Activity(_id);
        QueryEvents.Log.CompileStart(_id, kind);
    }

    internal static CompilationTrace? Begin(string kind) =>
        QueryEvents.Log.IsEnabled() ? new CompilationTrace(kind) : null;

    internal static void RecordCache(string outcome)
    {
        if (QueryEvents.Log.IsEnabled() && Current.Value is { _finished: false } scope)
            scope._cache = outcome switch
            {
                "hit" or "miss" or "canonical-hit" or "canonical-miss" or "diagnostic-command" => outcome,
                _ => "unknown",
            };
    }

    internal static Phase? BeginPhase(string name)
    {
        if (!QueryEvents.Log.IsEnabled() || Current.Value is not { _finished: false } scope)
            return null;

        return name switch
        {
            "lookup"
            or "build"
            or "parse"
            or "semantic.planning"
            or "semantic.execution-ir"
            or "semantic.rendering"
            or "emission"
            or "load-runnable-type"
            or "activate-query-row-runnable"
            or "canonical-identity"
            or "artifact-load" => new Phase(scope._id, name),
            _ => null,
        };
    }

    internal void Complete(object? query, bool artifact = false)
    {
        if (query != null)
        {
            ExecutionTrace.Link(query, _id);
            _outcome = "completed";
        }
        else if (artifact)
            _outcome = "rejected";
    }

    internal void Cancel() => _outcome = "canceled";

    public void Dispose()
    {
        _finished = true;
        Current.Value = _parent;
        using var activity = new QueryEvents.Activity(_id);
        QueryEvents.Log.CompileStop(_id, _outcome, _cache);
    }

    internal sealed class Phase : IDisposable
    {
        private readonly Guid _id = Guid.NewGuid();
        private readonly Guid _compilationId;
        private readonly string _name;

        internal Phase(Guid compilationId, string name)
        {
            _compilationId = compilationId;
            _name = name;
            using var activity = new QueryEvents.Activity(_id);
            QueryEvents.Log.PhaseStart(_id, compilationId, name);
        }

        public void Dispose()
        {
            using var activity = new QueryEvents.Activity(_id);
            QueryEvents.Log.PhaseStop(_id, _compilationId, _name);
        }
    }
}
