namespace Musoq.Plugins.Attributes;

/// <summary>Declares a nullable numeric kernel with an exact ordered merge proof supplied by the planner.</summary>
[AttributeUsage(AttributeTargets.Method, Inherited = true)]
internal sealed class OrderedAggregateFunctionAttribute : AggregateFunctionAttribute
{
    public OrderedAggregateFunctionAttribute(Type kernelType)
        : base(kernelType)
    {
        Inline = true;
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null;
        ExecutionPermissions = FunctionExecutionPermissions.OrderedPartialMerge;
    }
}
