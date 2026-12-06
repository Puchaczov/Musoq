using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;

namespace Musoq.Evaluator.Visitors;

public partial class RewriteQueryTraverseVisitor
    : InterpretationSchemaDefinitionSkippingTraverseVisitor<IScopeAwareExpressionVisitor>
{
    public override void Visit(InterpretCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(ParseCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(TryInterpretCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(TryParseCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(PartialInterpretCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(PartialParseCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    public override void Visit(InterpretAtCallNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Accept(Visitor);
    }

    private static bool IsInterpretFunctionCall(string methodName)
    {
        return methodName.Equals("Interpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("Parse", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("TryInterpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("TryParse", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("PartialInterpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("PartialParse", StringComparison.OrdinalIgnoreCase);
    }

    private static Node CreateInterpretCallNode(AccessMethodNode accessMethod)
    {
        var args = accessMethod.Arguments.Args;
        var schemaName = accessMethod.TypeParameter;

        if (string.IsNullOrEmpty(schemaName))
            throw MissingInterpretationSchemaParameter(
                accessMethod.Name,
                accessMethod.Arguments,
                accessMethod.FunctionToken.Span
            );

        if (accessMethod.Name.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 2)
                throw new InvalidOperationException("InterpretAt<SchemaName> requires 2 arguments: data and offset");

            return new InterpretAtCallNode(args[0], args[1], schemaName).CopySpansFrom(accessMethod);
        }

        if (args.Length < 1)
            throw new InvalidOperationException($"{accessMethod.Name}<SchemaName> requires 1 argument: data");

        var dataArg = args[0];

        if (accessMethod.Name.Equals("Parse", StringComparison.OrdinalIgnoreCase))
            return new ParseCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);

        if (accessMethod.Name.Equals("TryInterpret", StringComparison.OrdinalIgnoreCase))
            return new TryInterpretCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);

        if (accessMethod.Name.Equals("TryParse", StringComparison.OrdinalIgnoreCase))
            return new TryParseCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);

        if (accessMethod.Name.Equals("PartialInterpret", StringComparison.OrdinalIgnoreCase))
            return new PartialInterpretCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);

        if (accessMethod.Name.Equals("PartialParse", StringComparison.OrdinalIgnoreCase))
            return new PartialParseCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);

        return new InterpretCallNode(dataArg, schemaName).CopySpansFrom(accessMethod);
    }

    private static Node CreateInterpretCallNodeFromAliasedFrom(AliasedFromNode node)
    {
        var schemaName = node.TypeParameter;

        if (string.IsNullOrEmpty(schemaName))
            throw MissingInterpretationSchemaParameter(node.Identifier, node.Args, node.MethodSpan);

        var dataSource = node.Args.Args[0];

        if (node.Identifier.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase))
        {
            if (node.Args.Args.Length < 2)
                throw new InvalidOperationException(
                    $"InterpretAt<SchemaName> requires 2 arguments: data and offset, got {node.Args.Args.Length}"
                );

            var offset = node.Args.Args[1];
            return new InterpretAtCallNode(dataSource, offset, schemaName, node.ReturnType).CopySpansFrom(node);
        }

        if (node.Args.Args.Length < 1)
            throw new InvalidOperationException(
                $"{node.Identifier}<SchemaName> requires 1 argument: data, got {node.Args.Args.Length}"
            );

        if (node.Identifier.Equals("Parse", StringComparison.OrdinalIgnoreCase))
            return CopyInterpretationMethodSpan(new ParseCallNode(dataSource, schemaName, node.ReturnType), node);

        if (node.Identifier.Equals("TryInterpret", StringComparison.OrdinalIgnoreCase))
            return CopyInterpretationMethodSpan(
                new TryInterpretCallNode(dataSource, schemaName, node.ReturnType),
                node
            );

        if (node.Identifier.Equals("TryParse", StringComparison.OrdinalIgnoreCase))
            return CopyInterpretationMethodSpan(new TryParseCallNode(dataSource, schemaName, node.ReturnType), node);

        if (node.Identifier.Equals("PartialInterpret", StringComparison.OrdinalIgnoreCase))
            return CopyInterpretationMethodSpan(
                new PartialInterpretCallNode(dataSource, schemaName, node.ReturnType),
                node
            );

        if (node.Identifier.Equals("PartialParse", StringComparison.OrdinalIgnoreCase))
            return CopyInterpretationMethodSpan(
                new PartialParseCallNode(dataSource, schemaName, node.ReturnType),
                node
            );

        return CopyInterpretationMethodSpan(new InterpretCallNode(dataSource, schemaName, node.ReturnType), node);
    }

    private static T CopyInterpretationMethodSpan<T>(T target, AliasedFromNode source)
        where T : Node
    {
        if (source.MethodSpan is { } methodSpan)
            target.WithSpan(methodSpan);
        else
            target.CopySpansFrom(source);

        return target;
    }
}
