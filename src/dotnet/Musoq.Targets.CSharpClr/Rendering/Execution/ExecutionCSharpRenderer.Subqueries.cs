using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    internal IEnumerable<MemberDeclarationSyntax> RenderSubqueryMembers(ExecutionPlan owner)
    {
        var subqueries = ExecutionSubqueryPlans
            .SelfAndDescendants(owner)
            .SelectMany(static plan => ExecutionIrAnalysis.FlattenExpressions(plan.Body))
            .OfType<ExecutionSubquery>()
            .DistinctBy(static query => query.Identifier);
        foreach (var query in subqueries)
        {
            var final = query.Plan.FinalResult!;
            var shapeName = FinalSelectShapeNaming.CreateTypeName(final.Shape);
            var members = RenderClassMembers(query.Plan, final.TableName, shapeName, final.Shape.Fields);
            var names = new SubqueryMemberNames(query.Identifier, members, query.Plan);
            foreach (var member in members)
                yield return (MemberDeclarationSyntax)names.Visit(member)!;
            var method = RenderFinalShapeRowsMethod(
                query.Plan,
                SubqueryMethodName(query.Identifier),
                query.Identifier,
                final.TableName,
                shapeName,
                final.Shape.Fields,
                isSubqueryHelper: true,
                scalarField: query.StreamsScalar ? final.Shape.Fields[0] : null
            );
            method = method
                .WithModifiers(CreatePrivateStaticModifiers())
                .WithParameterList(
                    CreateRuntimeHelperParameterList(SubqueryScriptCaptures(query.Plan), SubqueryRuntimeContext())
                );
            var parameters =
                query.Lookup != null
                    ? Array.Empty<ParameterSyntax>()
                    : query
                        .Bindings.Select(
                            (binding, index) => CreateParameter($"__outer{index}", CreateTypeSyntax(binding.ReturnType))
                        )
                        .ToArray();
            yield return (MethodDeclarationSyntax)
                names.Visit(
                    method
                        .AddParameterListParameters(parameters)
                        .AddParameterListParameters(
                            query
                                .CteBindings.Select(binding =>
                                    CreateParameter(
                                        binding.ParameterName,
                                        SyntaxFactory.ParseTypeName($"IReadOnlyList<{binding.Shape.TypeName}>")
                                    )
                                )
                                .ToArray()
                        )
                )!;
        }
    }

    private ExpressionSyntax RenderSubquery(ExecutionSubquery query, ExecutionRenderContext context)
    {
        var final =
            query.Plan.FinalResult ?? throw new InvalidOperationException("Subquery has no final result shape.");
        if (!StreamResultInfoResolver.TryResolveRenderPlan(query.Plan, out var output))
            throw new NotSupportedException("Subquery result does not expose a native row result.");
        var rowType = query.StreamsScalar
            ? CreateTypeSyntax(final.Shape.Fields[0].Type).ToString()
            : output.FinalSinkPlans.StreamOutput.RowTypeName;
        if (query.Lookup is { } lookup)
            return RenderLookup(query, lookup, context);
        if (query.Summary is { } summary)
            return RenderSummaryComparison(query, summary, context);
        var rows = RenderSubqueryRows(query, context);
        if (query.Kind == SubqueryResultKind.Rows)
        {
            var streamOutput = output.FinalSinkPlans.StreamOutput;
            if (streamOutput.UsesGeneratedRow || streamOutput.ReturnsOwnedRows)
                return rows;
            var project = SyntaxFactory
                .SimpleLambdaExpression(
                    SyntaxFactory.Parameter(SyntaxFactory.Identifier("row")),
                    CSharpRenderer.CreateFinalTableRowExpression(streamOutput, "row")
                )
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.StaticKeyword)));
            return SyntaxFactory
                .InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        rows,
                        SyntaxFactory.IdentifierName("Select")
                    )
                )
                .WithArgumentList(CreateArgumentList(project));
        }
        var typeArguments = new List<string> { rowType };
        var callArguments = new List<ExpressionSyntax>();
        if (query.Kind is SubqueryResultKind.In or SubqueryResultKind.Any or SubqueryResultKind.All)
        {
            var operand = query.Operand ?? throw new InvalidOperationException("Comparison subquery has no operand.");
            typeArguments.Add(CreateTypeSyntax(operand.ReturnType).ToString());
            callArguments.Add(RenderExpression(operand, context));
        }
        callArguments.Add(rows);
        if (query.Kind != SubqueryResultKind.Exists)
        {
            var valueType = query.Kind == SubqueryResultKind.Scalar ? query.ReturnType : final.Shape.Fields[0].Type;
            typeArguments.Add(CreateTypeSyntax(valueType).ToString());
            callArguments.Add(RenderSubqueryRead(query, final.Shape.Fields[0], valueType));
            if (query.Kind is SubqueryResultKind.In or SubqueryResultKind.Any or SubqueryResultKind.All)
                callArguments.Add(RenderSubqueryComparison(query, context));
        }
        callArguments.Add(SyntaxFactory.IdentifierName("token"));
        return SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.ParseExpression(
                    $"global::Musoq.Runtime.SubqueryExecution.{query.Kind}<{string.Join(", ", typeArguments)}>"
                )
            )
            .WithArgumentList(CreateArgumentList(callArguments));
    }

    private IEnumerable<StatementSyntax> CreateSubqueryState(ExecutionPlan plan, ExecutionRenderContext context)
    {
        var queries = ExecutionIrAnalysis
            .FlattenExpressions(plan.Body)
            .OfType<ExecutionSubquery>()
            .Where(static query => query.Summary != null || query.Lookup != null)
            .DistinctBy(static query => query.Summary?.Identifier ?? query.Identifier);
        foreach (var query in queries)
        {
            if (query.Summary is { } summary)
                yield return CreateQuantifiedSummary(query, summary, context);
            if (query.Lookup is { } lookup)
                yield return CreateLookupIndex(query, lookup, context);
        }
    }

    private static StatementSyntax DeclareLazySubquery(string type, string name, ExpressionSyntax build)
    {
        var factory = SyntaxFactory.ParenthesizedLambdaExpression(build);
        var lazy = SyntaxFactory
            .ObjectCreationExpression(SyntaxFactory.ParseTypeName($"global::System.Lazy<{type}>"))
            .WithArgumentList(CreateArgumentList(factory));
        return CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), name, lazy);
    }

    private ExpressionSyntax RenderSubqueryRows(ExecutionSubquery query, ExecutionRenderContext context)
    {
        var arguments = new List<ExpressionSyntax>(CreateRuntimeHelperArguments(SubqueryRuntimeContext()));
        arguments.AddRange(SubqueryScriptCaptures(query.Plan).Select(CreateCapturedLocalArgument));
        if (query.Lookup == null)
            arguments.AddRange(query.Bindings.Select(binding => RenderExpression(binding, context)));
        arguments.AddRange(query.CapturedCteValues.Select(value => RenderExpression(value, context)));
        return SyntaxFactory
            .InvocationExpression(SyntaxFactory.IdentifierName(SubqueryMethodName(query.Identifier)))
            .WithArgumentList(CreateArgumentList(arguments));
    }

    private static ExpressionSyntax RenderSubqueryRead(
        ExecutionSubquery query,
        FieldBinding field,
        ExecutionTypeRef valueType
    )
    {
        if (query.StreamsScalar)
            return SyntaxFactory.ParseExpression("static value => value");

        var read = $"row.{EscapeIdentifier((field.AccessStrategy as GeneratedFieldAccess)?.FieldName ?? field.Name)}";
        return SyntaxFactory.ParseExpression($"static row => ({CreateTypeSyntax(valueType)}){read}");
    }

    private ExpressionSyntax RenderSubqueryComparison(ExecutionSubquery query, ExecutionRenderContext context)
    {
        var body = RenderExpression(query.ComparisonBody!, context);
        return SyntaxFactory
            .ParenthesizedLambdaExpression(
                SyntaxFactory.ParameterList(
                    SyntaxFactory.SeparatedList(
                        new[]
                        {
                            SyntaxFactory.Parameter(SyntaxFactory.Identifier("left")),
                            SyntaxFactory.Parameter(SyntaxFactory.Identifier("right")),
                        }
                    )
                ),
                body
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.StaticKeyword)));
    }

    private static string SubqueryMethodName(string identifier) => $"__Execute{identifier}";

    private ExecutionRenderContext SubqueryRuntimeContext()
    {
        var context = CreateIsolatedRenderContext();
        context.Session.IncludeTableResults = false;
        context.Session.IncludeCteRowResults = false;
        context.Session.IncludeCteIndexResults = false;
        return context;
    }

    private CapturedLocal[] SubqueryScriptCaptures(ExecutionPlan plan) =>
        ExecutionSubqueryPlans
            .SelfAndDescendants(plan)
            .SelectMany(static scope => ExecutionIrAnalysis.FlattenExpressions(scope.Body))
            .Select(expression =>
                expression switch
                {
                    ExecutionScriptParameterRead parameter => CreateCapturedLocal(parameter),
                    ExecutionScriptVariableRead variable => CreateCapturedLocal(variable),
                    _ => null,
                }
            )
            .OfType<CapturedLocal>()
            .DistinctBy(static capture => capture.Name)
            .ToArray();
}
