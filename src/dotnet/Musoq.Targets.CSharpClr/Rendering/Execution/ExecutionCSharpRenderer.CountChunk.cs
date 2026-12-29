using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private readonly record struct CountChunkInput(string Input, string Chunk, StatementSyntax Fallback);

    private BlockSyntax RenderFilteredCountChunk(
        (ExecutionVariable Variable, TypeSyntax Type) row,
        GlobalCountReduction count,
        CountChunkInput source,
        ExecutionRenderContext context
    )
    {
        var (item, itemType) = row;
        var (input, chunk, fallback) = source;
        var array = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{chunk}Array", 0);
        var index = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{item.Name}Index", 0);
        var matches = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{chunk}Matches", 0);
        var set = count.Set;
        var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
        var statements = CreateChunkedLoopBodyPrefix(
            item,
            SyntaxFactory.ParseExpression($"{array}[{index}]"),
            index,
            context
        );
        statements.Add(
            StatementEmitter.CreateIf(
                this.RenderBooleanCondition(count.Predicate!, context),
                SyntaxFactory.Block(SyntaxFactory.ParseStatement($"++{matches};"))
            )
        );

        // Fall back near overflow so a failing increment still occurs at the original row.
        var canMerge = SyntaxFactory.ParseExpression(
            $"{chunk} is {itemType}[] {array} && {EscapeIdentifier(set.Group.Name)} != null && {state}.Count <= long.MaxValue - {array}.Length"
        );
        return SyntaxFactory.Block(
            CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), chunk, SyntaxFactory.IdentifierName(input)),
            StatementEmitter.CreateIf(
                canMerge,
                SyntaxFactory.Block(
                    SyntaxFactory.ParseStatement($"long {matches} = 0L;"),
                    ChunkedLoopSyntaxFactory.CreateChunkIndexLoop(
                        index,
                        SyntaxFactory.ParseExpression($"{array}.Length"),
                        SyntaxFactory.Block(statements)
                    ),
                    SyntaxFactory.ParseStatement($"{state}.Count = checked({state}.Count + {matches});"),
                    SyntaxFactory.ContinueStatement()
                )
            ),
            fallback
        );
    }

    private StatementSyntax RenderExactCount(
        ExecutionForEach loop,
        StatementSyntax fallback,
        ExecutionRenderContext context
    )
    {
        var (group, set, _) = loop.GlobalCount!;
        var rows = ((ExecutionRowStream)loop.Source).Variable.Name;
        var source = CreateRowSourceVariableName(rows);
        var count = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{source}Count", 0);
        var counter = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{source}Counter", 0);
        var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
        return SyntaxFactory.IfStatement(
            SyntaxFactory.ParseExpression(
                $"{source} is global::Musoq.Schema.DataSources.IExactCountSource {counter} && "
                    + $"global::Musoq.Runtime.QueryProgressRuntime.TryGetExactCount({counter}, {EscapeIdentifier(rows)}, token, out var {count})"
            ),
            SyntaxFactory.Block(
                StatementEmitter.CreateIf(
                    SyntaxFactory.ParseExpression($"{count} > 0"),
                    SyntaxFactory.Block(
                        RenderEnsureAggregateGroup(group, context),
                        SyntaxFactory.ParseStatement($"{state}.Count = checked({state}.Count + {count});")
                    )
                )
            ),
            SyntaxFactory.ElseClause(SyntaxFactory.Block(fallback))
        );
    }

    private BlockSyntax RenderCountChunk(
        GlobalCountReduction count,
        CountChunkInput source,
        ExecutionRenderContext context
    )
    {
        var (input, chunk, body) = source;
        var (group, set, _) = count;
        var length = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{chunk}Length", 0);
        var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
        var update = SyntaxFactory.Block();
        if (context.Session.EmitChunkLoopCancellationChecks)
            update = update.AddStatements(QueryEmitter.GenerateCancellationCheck());
        update = update.AddStatements(
            RenderEnsureAggregateGroup(group, context),
            SyntaxFactory.ParseStatement($"{state}.Count = checked({state}.Count + (long){length});")
        );
        return SyntaxFactory.Block(
            CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), chunk, SyntaxFactory.IdentifierName(input)),
            StatementEmitter.CreateIf(
                SyntaxFactory.ParseExpression(
                    $"global::Musoq.Runtime.Helpers.ArrayChunkRows.TryGetCount({chunk}, out var {length})"
                ),
                SyntaxFactory.Block(
                    StatementEmitter.CreateIf(SyntaxFactory.ParseExpression($"{length} > 0"), update),
                    SyntaxFactory.ContinueStatement()
                )
            ),
            body
        );
    }
}
