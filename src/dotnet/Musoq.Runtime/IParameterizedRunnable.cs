using System.Collections.Generic;

namespace Musoq.Runtime;

public interface IParameterizedRunnable
{
    IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; }

    IReadOnlyList<ScriptParameterContract> ParameterContracts { get; }
}
