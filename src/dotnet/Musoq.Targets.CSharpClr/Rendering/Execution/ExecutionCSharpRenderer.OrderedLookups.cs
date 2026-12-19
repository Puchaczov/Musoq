using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private StatementSyntax CreateLookupIndex(
        ExecutionSubquery query,
        ExecutionOrderedLookup lookup,
        ExecutionRenderContext context
    )
    {
        if (!StreamResultInfoResolver.TryResolveRenderPlan(query.Plan, out var output))
            throw new NotSupportedException("The lookup requires a stream of candidate rows.");
        var rowType = output.FinalSinkPlans.StreamOutput.RowTypeName;
        var keyType = CreateTypeSyntax(query.Bindings[lookup.RangeBinding].ReturnType);
        var partition = lookup.PartitionType == null ? "int" : CreateTypeSyntax(lookup.PartitionType).ToString();
        var index = $"global::Musoq.Runtime.Helpers.AsOfJoinIndex<{rowType},{keyType},{partition}>";
        var arguments = new List<ExpressionSyntax>
        {
            RenderSubqueryRows(query, context),
            lookup.PartitionBinding == null
                ? SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression)
                : SyntaxFactory.ParseExpression(
                    $"static row => {LookupPartition(lookup, $"row.{LookupField(query, 2)}")}"
                ),
            SyntaxFactory.ParseExpression($"static row => row.{LookupField(query, 1)}"),
            SyntaxFactory.ParseExpression($"global::Musoq.Runtime.BinaryOpKind.{lookup.Comparison}"),
        };
        if (lookup.TieDescending is { } descending)
        {
            arguments.Add(
                SyntaxFactory.ParseExpression(
                    $"static row => row.{LookupField(query, lookup.PartitionBinding == null ? 2 : 3)}"
                )
            );
            arguments.Add(BooleanValue(descending));
            arguments.Add(
                SyntaxFactory.ParseExpression($"global::Musoq.Runtime.Ordering.NullOrdering.{lookup.TieNulls}")
            );
        }
        var build = SyntaxFactory
            .InvocationExpression(SyntaxFactory.ParseExpression($"{index}.Create"))
            .WithArgumentList(CreateArgumentList(arguments));
        return DeclareLazySubquery(index, LookupName(query), build);
    }

    private ExpressionSyntax RenderLookup(
        ExecutionSubquery query,
        ExecutionOrderedLookup lookup,
        ExecutionRenderContext context
    )
    {
        var probe = RenderExpression(query.Bindings[lookup.RangeBinding], context);
        var equality = lookup.PartitionBinding is { } binding
            ? LookupPartition(lookup, RenderExpression(query.Bindings[binding], context).ToString())
            : "default";
        return SyntaxFactory.ParseExpression(
            $"{LookupName(query)}.Value.Find({equality}, {probe})?.{LookupField(query, 0)}"
        );
    }

    private static string LookupPartition(ExecutionOrderedLookup lookup, string value)
    {
        var type = CreateTypeSyntax(lookup.PartitionType!);
        var arguments = lookup.NullablePartition
            ? $"({value}).HasValue, ({value}).GetValueOrDefault()"
            : $"true, {value}";
        return $"new global::Musoq.Runtime.Helpers.NativeEqualityKey<{type}>({arguments})";
    }

    private static string LookupName(ExecutionSubquery query) => $"__lookup{query.Identifier}";

    private static string LookupField(ExecutionSubquery query, int ordinal)
    {
        var field = query.Plan.FinalResult!.Shape.Fields[ordinal];
        return EscapeIdentifier((field.AccessStrategy as GeneratedFieldAccess)?.FieldName ?? field.Name);
    }
}
