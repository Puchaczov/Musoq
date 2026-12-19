using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    internal StatementSyntax RenderSerialProjectionLoop(
        TypedProjectionLoop loop,
        ExpressionSyntax sourceRows,
        Func<ExecutionAppendRow, ExpressionSyntax> createOutput,
        ExecutionRenderContext context,
        bool asynchronous = false
    ) =>
        RenderSerialProjectionStatements(
            loop,
            sourceRows,
            row => SyntaxFactory.YieldStatement(SyntaxKind.YieldReturnStatement, createOutput(row)),
            context,
            asynchronous
        );

    internal StatementSyntax RenderSerialProjectionStatements(
        TypedProjectionLoop loop,
        ExpressionSyntax sourceRows,
        Func<ExecutionAppendRow, StatementSyntax> append,
        ExecutionRenderContext context,
        bool asynchronous = false
    )
    {
        var statements = RenderProjectionBody(loop.Body, append, context).ToList();
        if (loop.Windows is { } windows)
            statements.InsertRange(0, AdvanceWindowState(windows, context));
        if (!ExecutionRowStreams.IsChunked(loop.SourceRows))
        {
            if (context.Session.EmitChunkLoopCancellationChecks && !context.Session.SkipInitialLoopCancellationCheck)
                statements.Insert(0, QueryEmitter.GenerateCancellationCheck());
            return WithWindowState(
                loop.Windows,
                StatementEmitter.CreateForeach(
                    EscapeIdentifier(loop.Source.Name),
                    sourceRows,
                    StatementEmitter.CreateBlock(statements)
                )
            );
        }

        return WithWindowState(
            loop.Windows,
            ChunkedLoopSyntaxFactory.Create(
                loop.Source,
                sourceRows,
                CreateChunkedLoopBreakTarget(loop.Source, context.Session),
                (access, index) =>
                {
                    var items = CreateChunkedLoopBodyPrefix(loop.Source, access, index, context);
                    items.AddRange(statements);
                    return items;
                },
                specializeChunkViews: !asynchronous,
                asynchronous: asynchronous,
                singleProjectionBody: true
            )
        );
    }

    private static StatementSyntax WithWindowState(ExecutionWindowStream? windows, StatementSyntax loop) =>
        windows is null ? loop : SyntaxFactory.Block(DeclareWindowState(windows).Append(loop));
}
