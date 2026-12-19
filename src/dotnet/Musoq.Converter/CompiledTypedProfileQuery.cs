using System.Collections.Generic;
using System.Threading;
using Musoq.Evaluator;
using Musoq.Evaluator.Diagnostics;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Converter;

public sealed class CompiledTypedProfileQuery<TOut>
    : IProfiledTypedRunnable<TOut>,
        IQueryProgressSource,
        ITypedQueryDiagnosticsProvider
{
    private readonly TypedProfileRunnableFactory<TOut> _factory;
    private readonly ISchemaProvider _schemaProvider;
    private readonly TypedRunState _runState;

    internal CompiledTypedProfileQuery(TypedProfileRunnableFactory<TOut> factory, ISchemaProvider schemaProvider)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _schemaProvider = schemaProvider ?? throw new ArgumentNullException(nameof(schemaProvider));
        _runState = new TypedRunState(factory.ParameterDefinitions);
    }

    public event QueryPhaseEventHandler PhaseChanged
    {
        add => _runState.AddPhaseChanged(value);
        remove => _runState.RemovePhaseChanged(value);
    }

    public event DataSourceEventHandler DataSourceProgress
    {
        add => _runState.AddDataSourceProgress(value);
        remove => _runState.RemoveDataSourceProgress(value);
    }

    public event QueryProgressEventHandler QueryProgress
    {
        add => _runState.AddQueryProgress(value);
        remove => _runState.RemoveQueryProgress(value);
    }

    public TypedParameterValues TypedParameters => _runState.TypedParameters;

    public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions => _runState.ParameterDefinitions;

    public IReadOnlyList<ScriptParameterContract> ParameterContracts => _runState.ParameterContracts;

    public IReadOnlyList<ScriptParameterDefinition> RequiredParameters => _runState.RequiredParameters;

    public TypedQueryDiagnostics Diagnostics => _factory.Diagnostics;

    public TypedQueryProfileResult<TOut> RunWithProfile()
    {
        return RunWithProfile(CancellationToken.None);
    }

    public TypedQueryProfileResult<TOut> RunWithProfile(CancellationToken token)
    {
        return RunWithProfile(_runState.CreateOptions(token));
    }

    public TypedQueryProfileResult<TOut> RunWithProfile(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var compiledQuery = _factory.CreateCompiledQuery(_schemaProvider);
        return compiledQuery.RunTypedProfile(options, _factory.Projector.Project);
    }
}
