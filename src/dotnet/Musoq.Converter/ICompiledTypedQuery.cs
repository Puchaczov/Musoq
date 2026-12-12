using System.Collections.Generic;
using System.Threading;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Converter;

public interface ICompiledTypedQuery<out TOut>
{
    event QueryPhaseEventHandler PhaseChanged;

    event DataSourceEventHandler DataSourceProgress;

    /// <summary>Gets concrete parameter slots.</summary>
    TypedParameterValues TypedParameters { get; }

    IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; }

    IReadOnlyList<ScriptParameterContract> ParameterContracts { get; }

    IReadOnlyList<ScriptParameterDefinition> RequiredParameters { get; }

    TypedQueryDiagnostics Diagnostics { get; }

    IEnumerable<TOut> Run(CancellationToken token, params MusoqSourceRows[] sources);

    IEnumerable<TOut> Run(TypedQueryRunOptions options, params MusoqSourceRows[] sources);
}
