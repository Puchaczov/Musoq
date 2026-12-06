namespace Musoq.Evaluator.IR.Execution;

internal static class CollectionStorageTypes
{
    internal static ExecutionExpression BindProjectedRead(ExecutionExpression expression)
    {
        var type = ReadType(expression);
        return type == expression.ReturnType ? expression : expression with { ReturnType = type };
    }

    internal static ExecutionTypeRef ReadType(ExecutionExpression expression) =>
        expression is ExecutionFieldRead { SourceReadType: { } storage } read
        && read.ReturnType != storage
        && UsesCollectionInterface(read.ReturnType.ResolveClrType(), storage.ResolveClrType())
            ? storage
            : expression.ReturnType;

    internal static bool UsesCollectionInterface(Type logical, Type storage) =>
        logical.IsArray && storage.IsInterface && storage.IsAssignableFrom(logical);
}
