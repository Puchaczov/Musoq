using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private StatementSyntax RenderOrderedBinaryRead(
        ExecutionForEach loop,
        OrderedBinaryRead plan,
        ExecutionRenderContext context
    )
    {
        var reader = plan.Read;
        var batches = SyntaxFactory
            .InvocationExpression(SyntaxFactory.ParseExpression("global::Musoq.Runtime.OrderedBinaryBatches.Read"))
            .WithArgumentList(
                CreateArgumentList(
                    RenderExpression(loop.Source, context),
                    SyntaxFactory.ParseExpression($"__musoqProgressContext == null ? {plan.Degree} : 1"),
                    SyntaxFactory.IdentifierName("token"),
                    SyntaxFactory.ParseExpression($"static () => new {reader.InterpreterTypeName}()"),
                    RenderBinaryWorker(loop.Item, plan, context)
                )
            );
        var count = CreateAggregateAccumulatorAccess(plan.Count.Group, plan.Count.Accumulator);
        var sum = CreateAggregateAccumulatorAccess(plan.Sum.Group, plan.Sum.Accumulator);
        var result = reader.Rows.Name + "Contribution";
        return SyntaxFactory.ForEachStatement(
            SyntaxFactory.IdentifierName("var"),
            SyntaxFactory.Identifier(result),
            batches,
            SyntaxFactory.Block(
                SyntaxFactory.ParseStatement($"if ({result}.Count == 0) continue;"),
                RenderEnsureAggregateGroup(plan.Group, context),
                SyntaxFactory.ParseStatement($"{result}.Commit(ref {count}, ref {sum});")
            )
        );
    }

    private ParenthesizedLambdaExpressionSyntax RenderBinaryWorker(
        ExecutionVariable item,
        OrderedBinaryRead plan,
        ExecutionRenderContext context
    )
    {
        var reader = plan.Read;
        var parameter = reader.Receiver!.Variable.Name;
        var totals = reader.Rows.Name + "Totals";
        var body = RenderBlock(plan.Decode, context)
            .AddStatements(
                SyntaxFactory.ParseStatement($"var {totals} = new global::Musoq.Runtime.BinaryBatchTotals();"),
                SyntaxFactory.IfStatement(
                    SyntaxFactory.ParseExpression($"{reader.Rows.Name} != null"),
                    SyntaxFactory.Block(RenderBatchReduction(plan, totals, context))
                ),
                SyntaxFactory.ReturnStatement(SyntaxFactory.IdentifierName(totals))
            );
        return SyntaxFactory
            .ParenthesizedLambdaExpression()
            .WithParameterList(
                SyntaxFactory.ParameterList(
                    SyntaxFactory.SeparatedList(
                        new[]
                        {
                            SyntaxFactory.Parameter(SyntaxFactory.Identifier(item.Name)),
                            SyntaxFactory.Parameter(SyntaxFactory.Identifier(parameter)),
                        }
                    )
                )
            )
            .WithBlock(body);
    }

    private ForEachStatementSyntax RenderBatchReduction(
        OrderedBinaryRead plan,
        string totals,
        ExecutionRenderContext context
    )
    {
        var batch = (ExecutionScalarRowStream)plan.Consume.Source;
        var terms = RenderBlock(plan.Consume.Body, context).Statements;
        var add = SyntaxFactory
            .InvocationExpression(SyntaxFactory.ParseExpression($"{totals}.Add"))
            .WithArgumentList(CreateArgumentList(RenderExpression(plan.Sum.AccumulatorInput!, context)));
        return SyntaxFactory.ForEachStatement(
            SyntaxFactory.IdentifierName("var"),
            SyntaxFactory.Identifier(plan.Consume.Item.Name),
            SyntaxFactory.ParseExpression($"{plan.Read.Rows.Name}.{batch.BatchMember}"),
            SyntaxFactory.Block(
                terms.Insert(0, QueryEmitter.GenerateCancellationCheck()).Add(SyntaxFactory.ExpressionStatement(add))
            )
        );
    }
}
