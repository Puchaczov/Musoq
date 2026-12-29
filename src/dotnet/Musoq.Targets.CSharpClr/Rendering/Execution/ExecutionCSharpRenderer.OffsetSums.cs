using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private StatementSyntax RenderOffsetSums(
        ExecutionForEach loop,
        OffsetSumReduction sums,
        ExecutionRenderContext context
    )
    {
        var name = GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"{loop.Item.Name}OffsetSums", 0);
        var offsets = string.Join(", ", sums.Terms.Select(term => SyntaxFactory.Literal(term.Offset).Text));
        var input = RenderExpression(sums.Input, context);
        var accumulate = CreateChunkedLoop(
            loop.Item,
            loop.Source,
            CreateChunkedLoopBreakTarget(loop.Item, context.Session),
            context,
            (item, index) =>
            {
                var body = CreateChunkedLoopBodyPrefix(loop.Item, item, index, context);
                body.Add(SyntaxFactory.ParseStatement($"{name}.Add({input});"));
                return body;
            }
        );
        var commit = new List<StatementSyntax> { RenderEnsureAggregateGroup(sums.Group, context) };
        for (var i = 0; i < sums.Terms.Count; i++)
        {
            var set = sums.Terms[i].Update;
            var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
            commit.Add(SyntaxFactory.ParseStatement($"{state}.Value = {name}.GetSum({i});"));
            commit.Add(SyntaxFactory.ParseStatement($"{state}.HasValue = true;"));
        }
        return SyntaxFactory.Block(
            SyntaxFactory.ParseStatement(
                $"var {name} = new global::Musoq.Runtime.IntegralOffsetSums(new long[] {{ {offsets} }});"
            ),
            accumulate,
            StatementEmitter.CreateIf(SyntaxFactory.ParseExpression($"{name}.HasValue"), SyntaxFactory.Block(commit))
        );
    }
}
