using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private sealed record FinalSinkRenderSetup(
        FinalProjectionSinkPlan SinkPlan,
        TypedProjectionLoop ProjectionLoop,
        IReadOnlyList<StatementSyntax> SourceSetupStatements,
        ExecutionRenderContext RenderContext,
        int EntryStatementCount
    );

    private static bool TryCreateFinalSinkMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        FinalProjectionSinkPlan sinkPlan,
        IEnumerable<StatementSyntax> leadingStatements,
        Func<FinalSinkRenderSetup, MethodDeclarationSyntax> createMethod,
        bool useQueryRunContext,
        out MethodDeclarationSyntax method,
        out QueryMethodRenderMetadata metadata
    )
    {
        method = null!;
        metadata = default;
        if (!sinkPlan.IsAccepted)
        {
            metadata = CreateRejectedSinkMetadata(sinkPlan);
            return false;
        }

        var renderArtifacts = executionRenderer.CreateTypedSinkSetupArtifacts(
            plan,
            sinkPlan.SourceScans,
            sinkPlan.SetupNodes,
            useQueryRunContext
        );
        var statements = new List<StatementSyntax>(leadingStatements);
        var leadingStatementCount = statements.Count;
        statements.AddRange(renderArtifacts.SetupStatements);

        var setup = new FinalSinkRenderSetup(
            sinkPlan,
            sinkPlan.ProjectionLoop!,
            statements,
            renderArtifacts.RenderContext,
            leadingStatementCount + renderArtifacts.EntryStatementCount
        );
        method = createMethod(setup);
        metadata = sinkPlan.ResultMetadata;
        return true;
    }

    private static LocalDeclarationStatementSyntax CreateSourceRowsLocalDeclaration(
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        string sourceRowsName,
        ExecutionRenderContext? renderContext = null
    )
    {
        var rows = RenderFinalSinkExpression(executionRenderer, projectionLoop.SourceRows, renderContext);
        // Replay storage already owns its list. Present it as a single retained chunk.
        if (projectionLoop.CanUseParallel)
            rows = ExecutionCSharpRenderer.CreateParallelSourceChunks(projectionLoop.SourceRows, rows);
        return CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), sourceRowsName, rows);
    }

    private static ExpressionSyntax RenderFinalSinkExpression(
        ExecutionCSharpRenderer executionRenderer,
        ExecutionExpression expression,
        ExecutionRenderContext? renderContext = null
    ) =>
        renderContext == null
            ? executionRenderer.RenderFinalSinkExpression(expression)
            : executionRenderer.RenderFinalSinkExpression(expression, renderContext);

    private static ParenthesizedLambdaExpressionSyntax RenderFinalSinkOptionalGeneratedRowProjection(
        ExecutionCSharpRenderer executionRenderer,
        ExecutionBlock optionalProjectionBody,
        ExecutionVariable source,
        ExecutionRenderContext renderContext
    ) => executionRenderer.RenderFinalSinkOptionalGeneratedRowProjection(optionalProjectionBody, source, renderContext);
}
