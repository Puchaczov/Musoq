using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private void AddValueProjection(
        ExecutionPlan plan,
        ExecutionCSharpRenderer renderer,
        string queryId,
        FinalProjectionSinkPlan sink
    )
    {
        var loop = sink.ProjectionLoop!;
        var setup = renderer.CreateTypedSinkSetupArtifacts(
            plan,
            sink.SourceScans,
            sink.SetupNodes,
            useQueryRunContext: true
        );
        var context = setup.RenderContext;
        var statements = new List<StatementSyntax>();
        statements.AddRange(ExecutionCSharpRenderer.CreateOpeningPhaseStatements(plan.Body, queryId));
        statements.AddRange(setup.SetupStatements.Take(setup.EntryStatementCount));
        var projection = renderer.RenderSerialProjectionStatements(
            loop,
            renderer.RenderFinalSinkExpression(loop.SourceRows, context),
            row => renderer.RenderValueCallbacks(row, context),
            context
        );
        statements.Add(
            CreateProjectionExecution(
                plan.Body,
                queryId,
                setup.SetupStatements.Skip(setup.EntryStatementCount),
                projection
            )
        );
        statements.Add(
            SyntaxFactory.ReturnStatement(SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression))
        );
        var method = (MethodDeclarationSyntax)
            SyntaxFactory.ParseMemberDeclaration(
                "public bool TryConsume<TConsumer>(QueryRunContext queryContext, ref TConsumer consumer) where TConsumer : struct, global::Musoq.Runtime.IQueryValueConsumer { }"
            )!;
        _context.AddClassMember(method.WithBody(SyntaxFactory.Block(statements)));
    }
}
