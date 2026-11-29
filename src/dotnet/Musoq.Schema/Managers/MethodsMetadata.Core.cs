using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;

namespace Musoq.Schema.Managers;

public partial class MethodsMetadata
{
    private Dictionary<(string Name, MethodInfo Method), int> _methodIndexCache = new();

    private Dictionary<string, List<MethodInfo>> _methods;
    private Dictionary<string, string> _normalizedToOriginalMethodNames;
    private ImmutableArray<SqlFunctionDescriptor> _functions;

    private static readonly ConditionalWeakTable<MethodInfo, ParameterMetadataInfo> ParameterMetadata = new();
    private static readonly ConditionalWeakTable<MethodInfo, AggregateDeclaration> AggregateDeclarations = new();

    private readonly ConcurrentDictionary<
        MethodResolutionKey,
        (bool Found, int Index, string? ActualName)
    > _annotatedMethodCache = new();

    private readonly ConcurrentDictionary<
        MethodResolutionKey,
        (bool Found, int Index, string? ActualName)
    > _aggregationMethodCache = new();

    /// <summary>
    ///     Initialize object.
    /// </summary>
    public MethodsMetadata()
    {
        _methods = new Dictionary<string, List<MethodInfo>>();
        _normalizedToOriginalMethodNames = new Dictionary<string, string>();
    }

    private static ParameterMetadataInfo GetCachedParameterMetadata(MethodInfo method)
    {
        return ParameterMetadata.GetValue(
            method,
            static declaration => new ParameterMetadataInfo(declaration.GetParameters())
        );
    }

    private static ParameterInfo[] GetCachedParameters(MethodInfo method)
    {
        return GetCachedParameterMetadata(method).Parameters;
    }

    private int GetCachedMethodIndex(string name, MethodInfo method)
    {
        return _methodIndexCache.TryGetValue((name, method), out var index) ? index : _methods[name].IndexOf(method);
    }

    private static bool IsAggregateDeclaration(MethodInfo method)
    {
        return AggregateDeclarations
            .GetValue(
                method,
                static declaration =>
                    declaration.GetCustomAttribute<AggregateFunctionAttribute>() is not null
                        ? AggregateDeclaration.Aggregate
                        : AggregateDeclaration.Scalar
            )
            .IsAggregate;
    }

    private sealed record AggregateDeclaration(bool IsAggregate)
    {
        public static readonly AggregateDeclaration Aggregate = new(true);
        public static readonly AggregateDeclaration Scalar = new(false);
    }
}
