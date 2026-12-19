using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private static bool TryCreateTypedDirectProjectionMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        string rowsMethodName,
        TypedOutputBinding binding,
        FinalProjectionSinkPlan sinkPlan,
        bool useQueryRunContext,
        out MethodDeclarationSyntax method,
        out QueryMethodRenderMetadata metadata
    )
    {
        return TryCreateFinalSinkMethod(
            plan,
            executionRenderer,
            sinkPlan,
            [],
            setup =>
                CreateTypedDirectProjectionMethod(
                    rowsMethodName,
                    binding,
                    executionRenderer,
                    setup.ProjectionLoop,
                    setup.SourceSetupStatements,
                    setup.RenderContext
                ),
            useQueryRunContext,
            out method,
            out metadata
        );
    }

    private static MethodDeclarationSyntax CreateTypedDirectProjectionMethod(
        string rowsMethodName,
        TypedOutputBinding binding,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        IReadOnlyList<StatementSyntax> sourceSetupStatements,
        ExecutionRenderContext renderContext
    )
    {
        const string sourceRowsName = "__musoqTypedSourceRows";
        var statements = new List<StatementSyntax>(sourceSetupStatements);
        if (projectionLoop.CanUseParallel)
        {
            statements.Add(
                CreateSourceRowsLocalDeclaration(executionRenderer, projectionLoop, sourceRowsName, renderContext)
            );
            statements.Add(
                SyntaxFactory.ReturnStatement(
                    CreateProjectValuesChunkedParallelInvocation(
                        binding,
                        executionRenderer,
                        projectionLoop,
                        sourceRowsName,
                        renderContext
                    )
                )
            );
        }
        else
        {
            statements.Add(
                executionRenderer.RenderSerialProjectionLoop(
                    projectionLoop,
                    executionRenderer.RenderFinalSinkExpression(projectionLoop.SourceRows, renderContext),
                    row => CreateTypedProjection(binding, executionRenderer, row, renderContext),
                    renderContext
                )
            );
        }

        return SyntaxFactory
            .MethodDeclaration(
                SyntaxFactory
                    .GenericName(nameof(IEnumerable<object>))
                    .WithTypeArgumentList(
                        SyntaxFactory.TypeArgumentList(
                            SyntaxFactory.SingletonSeparatedList<TypeSyntax>(CreateTypeSyntax(binding.OutputType))
                        )
                    ),
                SyntaxFactory.Identifier(rowsMethodName)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)))
            .WithParameterList(MethodDeclarationHelper.CreateTypedRunContextParameterList())
            .WithBody(SyntaxFactory.Block(statements));
    }

    private static InvocationExpressionSyntax CreateProjectValuesChunkedParallelInvocation(
        TypedOutputBinding binding,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        string sourceRowsName,
        ExecutionRenderContext renderContext
    )
    {
        return CreateFinalProjectionInvocation(
            new FinalProjectionInvocationSpec(
                FinalProjectionInvocationKind.TypedChunkedValuesParallel,
                CreateSourceTypeSyntax(projectionLoop.Source),
                CreateTypeSyntax(binding.OutputType),
                sourceRowsName,
                CreatePredicateLambda(executionRenderer, projectionLoop, renderContext),
                CreateProjectionLambda(binding, executionRenderer, projectionLoop, renderContext),
                projectionLoop.MaxDegreeOfParallelism
            )
        );
    }

    private static ParenthesizedLambdaExpressionSyntax CreatePredicateLambda(
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        ExecutionRenderContext? renderContext = null
    )
    {
        var body =
            projectionLoop.Predicate == null
                ? SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression)
                : executionRenderer.RenderPredicateExpression(projectionLoop.Predicate, renderContext);

        return CreateSourceLambda(projectionLoop.Source, body);
    }

    private static ParenthesizedLambdaExpressionSyntax CreateProjectionLambda(
        TypedOutputBinding binding,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        ExecutionRenderContext? renderContext = null
    )
    {
        return CreateSourceLambda(
            projectionLoop.Source,
            CreateTypedProjection(binding, executionRenderer, projectionLoop.AppendRow, renderContext)
        );
    }

    private static ExpressionSyntax CreateTypedProjection(
        TypedOutputBinding binding,
        ExecutionCSharpRenderer renderer,
        ExecutionAppendRow row,
        ExecutionRenderContext? context
    ) =>
        binding.CreateOutputExpression(
            row.Values.Select(value => RenderFinalSinkExpression(renderer, value.Value, context)).ToArray()
        );

    private static ParenthesizedLambdaExpressionSyntax CreateSourceLambda(
        ExecutionVariable source,
        ExpressionSyntax expression
    )
    {
        return SyntaxFactory
            .ParenthesizedLambdaExpression(expression)
            .WithParameterList(
                SyntaxFactory.ParameterList(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Parameter(SyntaxFactory.Identifier(EscapeIdentifier(source.Name)))
                    )
                )
            );
    }

    private static TypeSyntax CreateSourceTypeSyntax(ExecutionVariable source)
    {
        return string.IsNullOrWhiteSpace(source.GeneratedRowTypeName)
            ? CreateTypeSyntax(source.Type)
            : SyntaxFactory.ParseTypeName(source.GeneratedRowTypeName);
    }

    private static LocalDeclarationStatementSyntax CreateLocalDeclaration(
        TypeSyntax type,
        string name,
        ExpressionSyntax initializer
    )
    {
        return SyntaxFactory.LocalDeclarationStatement(
            SyntaxFactory
                .VariableDeclaration(type)
                .WithVariables(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory
                            .VariableDeclarator(SyntaxFactory.Identifier(name))
                            .WithInitializer(SyntaxFactory.EqualsValueClause(initializer))
                    )
                )
        );
    }

    private static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";
    }
}
