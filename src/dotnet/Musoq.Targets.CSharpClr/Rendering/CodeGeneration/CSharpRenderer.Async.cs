using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private void AddTypedColumns(TableViaRowsResultInfo result)
    {
        var columns = ClassEmitter.CreateResultColumns(result).NormalizeWhitespace();
        _context.AddClassMember(
            SyntaxFactory.ParseMemberDeclaration(
                $"public ResultColumns ResultColumns {{get;}} = new ResultColumns({columns});"
            )!
        );
    }

    private void AddAsyncProjection(
        ExecutionPlan plan,
        ExecutionCSharpRenderer renderer,
        string queryId,
        FinalProjectionSinkPlan sink,
        TypedOutputBinding? binding
    )
    {
        if (sink.AsyncProjectionBody is not { } body)
            return;
        var loop = sink.ProjectionLoop!;
        var output =
            binding == null
                ? "IReadOnlyRow"
                : CreateTypeSyntax(binding.OutputType).NormalizeWhitespace().ToFullString();
        _context.AsyncOutputType = output;
        var setup = renderer.CreateTypedSinkSetupArtifacts(
            plan,
            sink.SourceScans,
            sink.SetupNodes,
            useQueryRunContext: true,
            asynchronous: true
        );
        var statements = new List<StatementSyntax>
        {
            SyntaxFactory.ParseStatement("var provider=queryContext.Provider!;"),
            SyntaxFactory.ParseStatement(
                "var sourceRuntimeSettingsBySourceContextId=queryContext.SourceRuntimeSettingsBySourceContextId;"
            ),
            SyntaxFactory.ParseStatement("var sourceExecutionPlans=queryContext.SourceExecutionPlans;"),
            SyntaxFactory.ParseStatement("var logger=queryContext.Logger!;"),
        };
        statements.AddRange(ExecutionCSharpRenderer.CreateOpeningPhaseStatements(plan.Body, queryId));
        statements.AddRange(setup.SetupStatements.Take(setup.EntryStatementCount));
        var reads = new List<StatementSyntax>();
        reads.AddRange(
            CreateDirectProjectionPhaseStatements(
                plan.Body,
                queryId,
                QueryPhase.Begin,
                QueryPhase.From,
                useInstanceHandler: false
            )
        );
        reads.AddRange(setup.SetupStatements.Skip(setup.EntryStatementCount));
        reads.AddRange(
            CreateDirectProjectionPhaseStatements(
                plan.Body,
                queryId,
                QueryPhase.Where,
                QueryPhase.GroupBy,
                QueryPhase.Select,
                useInstanceHandler: false
            )
        );
        var source = renderer.RenderFinalSinkExpression(loop.SourceRows, setup.RenderContext);
        var configured = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                source,
                SyntaxFactory.IdentifierName("ConfigureAwait")
            ),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(SyntaxFactory.LiteralExpression(SyntaxKind.FalseLiteralExpression))
                )
            )
        );
        reads.Add(
            renderer.RenderSerialProjectionLoop(
                loop,
                body,
                configured,
                row =>
                    binding == null
                        ? renderer.RenderFinalSinkGeneratedRowCreation(row, setup.RenderContext)
                        : CreateTypedProjection(binding, renderer, row, setup.RenderContext),
                setup.RenderContext,
                asynchronous: true
            )
        );
        statements.Add(
            SyntaxFactory.TryStatement(
                SyntaxFactory.Block(reads),
                default,
                SyntaxFactory.FinallyClause(
                    SyntaxFactory.Block(ExecutionCSharpRenderer.CreateClosingPhaseStatements(plan.Body, queryId))
                )
            )
        );
        var method = SyntaxFactory
            .MethodDeclaration(SyntaxFactory.ParseTypeName($"IAsyncEnumerable<{output}>"), "StreamAsync")
            .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword), SyntaxFactory.Token(SyntaxKind.AsyncKeyword))
            .AddParameterListParameters(
                SyntaxFactory
                    .Parameter(SyntaxFactory.Identifier("queryContext"))
                    .WithType(SyntaxFactory.IdentifierName(nameof(QueryRunContext)))
            )
            .WithBody(SyntaxFactory.Block(statements));
        _context.AddClassMember(method);
    }
}
