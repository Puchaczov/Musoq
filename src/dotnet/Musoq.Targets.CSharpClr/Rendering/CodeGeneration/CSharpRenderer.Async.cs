using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private void AddTypedColumns(StreamResultInfo result)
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
        if (sink.AsyncProjectionBody is null)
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
        var statements = new List<StatementSyntax>();
        statements.AddRange(ExecutionCSharpRenderer.CreateOpeningPhaseStatements(plan.Body, queryId));
        statements.AddRange(setup.SetupStatements.Take(setup.EntryStatementCount));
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
        var projection = renderer.RenderSerialProjectionLoop(
            loop,
            configured,
            row =>
                binding == null
                    ? renderer.RenderFinalSinkGeneratedRowCreation(row, setup.RenderContext)
                    : CreateTypedProjection(binding, renderer, row, setup.RenderContext),
            setup.RenderContext,
            asynchronous: true
        );
        statements.Add(
            CreateProjectionExecution(
                plan.Body,
                queryId,
                setup.SetupStatements.Skip(setup.EntryStatementCount),
                projection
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

    private static TryStatementSyntax CreateProjectionExecution(
        ExecutionBlock block,
        string queryId,
        IEnumerable<StatementSyntax> sourceSetup,
        StatementSyntax projection
    )
    {
        var reads = new List<StatementSyntax>();
        reads.AddRange(
            CreateDirectProjectionPhaseStatements(
                block,
                queryId,
                QueryPhase.Begin,
                QueryPhase.From,
                useInstanceHandler: false
            )
        );
        reads.AddRange(sourceSetup);
        reads.AddRange(
            CreateDirectProjectionPhaseStatements(
                block,
                queryId,
                QueryPhase.Where,
                QueryPhase.GroupBy,
                QueryPhase.Select,
                useInstanceHandler: false
            )
        );
        reads.Add(projection);
        return SyntaxFactory.TryStatement(
            SyntaxFactory.Block(reads),
            default,
            SyntaxFactory.FinallyClause(
                SyntaxFactory.Block(ExecutionCSharpRenderer.CreateClosingPhaseStatements(block, queryId))
            )
        );
    }
}
