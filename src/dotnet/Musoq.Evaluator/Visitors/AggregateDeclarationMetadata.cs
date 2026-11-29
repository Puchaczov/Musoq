using System.Reflection;
using System.Runtime.CompilerServices;
using Musoq.Plugins.Attributes;

namespace Musoq.Evaluator.Visitors;

/// <summary>Metadata of a CLR declaration reused during overload selection and binding.</summary>
internal sealed class AggregateDeclarationMetadata
{
    private static readonly ConditionalWeakTable<MethodInfo, AggregateDeclarationMetadata> Declarations = new();

    private AggregateDeclarationMetadata(MethodInfo method)
    {
        IsAggregate = method.GetCustomAttribute<AggregateFunctionAttribute>() is not null;
        if (!IsAggregate)
            return;

        var parameters = method.GetParameters();
        _parentParameters = new bool[parameters.Length];
        foreach (var parameter in parameters)
        {
            if (parameter.GetCustomAttribute<AggregateParentAttribute>() is null)
                continue;

            _parentParameters[parameter.Position] = true;
            if (FirstParentParameter < 0)
                FirstParentParameter = parameter.Position;
        }
    }

    private readonly bool[] _parentParameters = [];

    public bool IsAggregate { get; }

    public int ParameterCount => _parentParameters.Length;

    public int FirstParentParameter { get; } = -1;

    public bool IsParentParameter(int index) => _parentParameters[index];

    public static AggregateDeclarationMetadata For(MethodInfo method) =>
        Declarations.GetValue(method, static declaration => new AggregateDeclarationMetadata(declaration));
}
