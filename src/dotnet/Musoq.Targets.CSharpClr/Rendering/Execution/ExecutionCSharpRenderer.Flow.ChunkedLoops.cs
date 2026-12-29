using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private IEnumerable<StatementSyntax> RenderForEachStream(ExecutionForEach forEach, ExecutionRenderContext context)
    {
        if (ExecutionRowStreams.IsScalar(forEach.Source))
            return RenderScalarForEach(forEach, context);

        return ExecutionRowStreams.IsChunked(forEach.Source)
            ? RenderChunkedForEach(forEach, context)
            : RenderForEach(forEach, context);
    }

    private IEnumerable<StatementSyntax> RenderForEachWithOrdinalityStream(
        ExecutionForEachWithOrdinality forEach,
        ExecutionRenderContext context
    )
    {
        if (ExecutionRowStreams.IsScalar(forEach.Source))
            return [RenderScalarForEachWithOrdinality(forEach, context)];

        return ExecutionRowStreams.IsChunked(forEach.Source)
            ? RenderChunkedForEachWithOrdinality(forEach, context)
            : RenderForEachWithOrdinality(forEach, context);
    }

    private StatementSyntax RenderMaterializeListStream(
        ExecutionMaterializeList materialize,
        ExecutionRenderContext context
    )
    {
        return ExecutionRowStreams.IsChunked(materialize.Source)
            ? RenderMaterializeChunkedList(materialize, context)
            : RenderMaterializeList(materialize, context);
    }

    private IEnumerable<StatementSyntax> RenderMaterializeFilteredListStream(
        ExecutionMaterializeFilteredList materialize,
        ExecutionRenderContext context
    )
    {
        return ExecutionRowStreams.IsChunked(materialize.Source)
            ? RenderMaterializeFilteredChunkedList(materialize, context)
            : RenderMaterializeFilteredList(materialize, context);
    }

    private IEnumerable<StatementSyntax> RenderChunkedForEach(ExecutionForEach forEach, ExecutionRenderContext context)
    {
        if (forEach.Windows is { } windows)
            foreach (var declaration in DeclareWindowState(windows))
                yield return declaration;
        var loop = RenderChunkedForEachCore(forEach.Item, forEach.Source, forEach.Body, forEach, context);
        if (forEach.PartitionedAggregate is not null)
            loop = RenderPartitionedAggregate(forEach, loop, context);
        yield return forEach.ProbeFilter is { } filter ? OfferProbeFilter(filter, loop) : loop;
    }

    private static StatementSyntax OfferProbeFilter(ExecutionProbeFilter filter, StatementSyntax loop)
    {
        var offer = SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.ParseExpression("global::Musoq.Schema.Optimization.Int32ProbeFilter.Offer")
            )
            .WithArgumentList(
                CreateArgumentList(
                    SyntaxFactory.IdentifierName(CreateRowSourceVariableName(filter.Rows.Name)),
                    CreateStringLiteral(filter.Column),
                    SyntaxFactory.IdentifierName(filter.Hash.Name),
                    SyntaxFactory.IdentifierName("token")
                )
            );
        return SyntaxFactory.UsingStatement(null, offer, StatementEmitter.CreateBlock(loop));
    }

    private IEnumerable<StatementSyntax> RenderScalarForEach(ExecutionForEach forEach, ExecutionRenderContext context)
    {
        yield return RenderScalarForEachCore(forEach.Item, forEach.Source, forEach.Body, forEach, context);
    }

    private StatementSyntax RenderScalarForEachWithOrdinality(
        ExecutionForEachWithOrdinality forEach,
        ExecutionRenderContext context
    )
    {
        return StatementEmitter.CreateBlock(
            CreateLocalDeclaration(
                CreateTypeSyntax(typeof(int)),
                forEach.Ordinal.Name,
                SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
            ),
            RenderScalarForEachCore(forEach.Item, forEach.Source, forEach.Body, forEach, context)
        );
    }

    private StatementSyntax RenderScalarForEachCore(
        ExecutionVariable item,
        ExecutionExpression source,
        ExecutionBlock body,
        ExecutionNode operatorNode,
        ExecutionRenderContext context
    )
    {
        var session = context.Session;
        var sourceExpression = RenderExpression(source, context);
        var bodyStatements = new List<StatementSyntax>();

        if (session.EmitChunkLoopCancellationChecks)
            bodyStatements.Add(QueryEmitter.GenerateCancellationCheck());

        bodyStatements.Add(CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), item.Name, sourceExpression));
        bodyStatements.AddRange(
            LoopOperatorProfilingStatementFactory.Create(
                IsOperatorProfilingEnabledFor(context),
                session.OperatorCatalog,
                operatorNode
            )
        );
        bodyStatements.AddRange(RenderBlock(body, context).Statements);

        if (operatorNode is ExecutionForEachWithOrdinality ordinality)
        {
            bodyStatements.Add(
                SyntaxFactory.ExpressionStatement(
                    SyntaxFactory.PrefixUnaryExpression(
                        SyntaxKind.PreIncrementExpression,
                        SyntaxFactory.IdentifierName(ordinality.Ordinal.Name)
                    )
                )
            );
        }

        return StatementEmitter.CreateIf(
            SyntaxFactory.BinaryExpression(
                SyntaxKind.NotEqualsExpression,
                sourceExpression,
                SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression)
            ),
            StatementEmitter.CreateBlock(bodyStatements)
        );
    }

    private IEnumerable<StatementSyntax> RenderChunkedForEachWithOrdinality(
        ExecutionForEachWithOrdinality forEach,
        ExecutionRenderContext context
    )
    {
        yield return RenderChunkedForEachWithOrdinalityCore(
            forEach.Item,
            forEach.Source,
            forEach.Ordinal,
            forEach.Body,
            forEach,
            context
        );
    }

    private StatementSyntax RenderChunkedForEachCore(
        ExecutionVariable item,
        ExecutionExpression source,
        ExecutionBlock body,
        ExecutionNode operatorNode,
        ExecutionRenderContext context
    )
    {
        var session = context.Session;
        var breakTarget = CreateChunkedLoopBreakTarget(item, session);
        var reservation = (operatorNode as ExecutionForEach)?.HashReservation;
        return CreateChunkedLoop(
            item,
            source,
            breakTarget,
            context,
            (itemAccessExpression, indexVariableName) =>
            {
                var bodyStatements = CreateChunkedLoopBodyPrefix(
                    item,
                    itemAccessExpression,
                    indexVariableName,
                    context
                );
                bodyStatements.AddRange(
                    LoopOperatorProfilingStatementFactory.Create(
                        IsOperatorProfilingEnabledFor(context),
                        session.OperatorCatalog,
                        operatorNode
                    )
                );
                if (reservation is not null)
                    bodyStatements.Add(HashReservationSyntax.Reserve(reservation, indexVariableName));
                if (operatorNode is ExecutionForEach { Windows: { } windows })
                    bodyStatements.AddRange(AdvanceWindowState(windows, context));
                bodyStatements.AddRange(
                    ChunkedLoopBreakRewriter.Rewrite(RenderBlock(body, context).Statements, breakTarget)
                );
                return bodyStatements;
            },
            operatorNode is ExecutionForEach loop ? PrepareChunk(loop, context) : null,
            reservation is null ? null : HashReservationSyntax.BeginChunk(reservation)
        );
    }

    private Func<string, string, StatementSyntax, StatementSyntax>? PrepareChunk(
        ExecutionForEach loop,
        ExecutionRenderContext context
    )
    {
        if (IsOperatorProfilingEnabledFor(context) || context.Session.SkipInitialLoopCancellationCheck)
            return null;
        if (loop.LeadingSkipCounter is { } skip)
        {
            var token = context.Session.EmitChunkLoopCancellationChecks ? "token" : "default";
            return (input, chunk, body) =>
                SyntaxFactory.Block(
                    SyntaxFactory.ParseStatement(
                        $"var {chunk} = global::Musoq.Runtime.Helpers.ArrayChunkRows.SkipPrefix({input}, ref {EscapeIdentifier(skip.Name)}, {token});"
                    ),
                    body
                );
        }
        if (loop.GlobalCount is { } count)
        {
            if (count.Predicate is null)
                return (input, chunk, body) => RenderCountChunk(count, new(input, chunk, body), context);
            if (
                loop.Source is not ExecutionRowStream { HasRecordBatches: true }
                && ChunkedLoopSyntaxFactory.GetFastPathItemType(loop.Item) is { } itemType
            )
                return (input, chunk, body) =>
                    RenderFilteredCountChunk((loop.Item, itemType), count, new(input, chunk, body), context);
        }
        return null;
    }

    private StatementSyntax RenderChunkedForEachWithOrdinalityCore(
        ExecutionVariable item,
        ExecutionExpression source,
        ExecutionVariable ordinal,
        ExecutionBlock body,
        ExecutionNode operatorNode,
        ExecutionRenderContext context
    )
    {
        var session = context.Session;
        var breakTarget = CreateChunkedLoopBreakTarget(item, session);
        return StatementEmitter.CreateBlock(
            CreateLocalDeclaration(
                CreateTypeSyntax(typeof(int)),
                ordinal.Name,
                SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
            ),
            CreateChunkedLoop(
                item,
                source,
                breakTarget,
                context,
                (itemAccessExpression, indexVariableName) =>
                {
                    var bodyStatements = CreateChunkedLoopBodyPrefix(
                        item,
                        itemAccessExpression,
                        indexVariableName,
                        context
                    );
                    bodyStatements.AddRange(
                        LoopOperatorProfilingStatementFactory.Create(
                            IsOperatorProfilingEnabledFor(context),
                            session.OperatorCatalog,
                            operatorNode
                        )
                    );
                    bodyStatements.AddRange(
                        ChunkedLoopBreakRewriter.Rewrite(RenderBlock(body, context).Statements, breakTarget)
                    );
                    bodyStatements.Add(
                        SyntaxFactory.ExpressionStatement(
                            SyntaxFactory.PrefixUnaryExpression(
                                SyntaxKind.PreIncrementExpression,
                                SyntaxFactory.IdentifierName(ordinal.Name)
                            )
                        )
                    );
                    return bodyStatements;
                }
            )
        );
    }

    private StatementSyntax CreateChunkedLoop(
        ExecutionVariable item,
        ExecutionExpression source,
        string breakTarget,
        ExecutionRenderContext context,
        Func<ExpressionSyntax, string, List<StatementSyntax>> createBodyStatements,
        Func<string, string, StatementSyntax, StatementSyntax>? prepareChunk = null,
        StatementSyntax? chunkPrelude = null
    )
    {
        return ChunkedLoopSyntaxFactory.Create(
            item,
            RenderExpression(source, context),
            breakTarget,
            createBodyStatements,
            prepareChunk,
            source is not ExecutionRowStream { HasRecordBatches: true },
            chunkPrelude: chunkPrelude
        );
    }

    private static string CreateChunkedLoopBreakTarget(ExecutionVariable item, ExecutionRenderSession session)
    {
        var disambiguator = session.ChunkedLoopBreakTargetCount++;
        return GeneratedRowNamingPolicy.CreateRendererIdentifierCandidate($"__{item.Name}ChunkLoopEnd", disambiguator);
    }

    private List<StatementSyntax> CreateChunkedLoopBodyPrefix(
        ExecutionVariable item,
        ExpressionSyntax itemAccessExpression,
        string indexVariableName,
        ExecutionRenderContext context
    )
    {
        var bodyStatements = new List<StatementSyntax>();

        if (context.Session.EmitChunkLoopCancellationChecks)
            bodyStatements.Add(
                CreatePeriodicCancellationCheck(indexVariableName, context.Session.SkipInitialLoopCancellationCheck)
            );

        bodyStatements.Add(
            CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), item.Name, itemAccessExpression)
        );

        return bodyStatements;
    }

    private static IfStatementSyntax CreatePeriodicCancellationCheck(
        string indexVariableName,
        bool skipInitial = false,
        int mask = 1023
    )
    {
        ExpressionSyntax condition = SyntaxFactory.BinaryExpression(
            SyntaxKind.EqualsExpression,
            SyntaxFactory.ParenthesizedExpression(
                SyntaxFactory.BinaryExpression(
                    SyntaxKind.BitwiseAndExpression,
                    SyntaxFactory.IdentifierName(indexVariableName),
                    SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(mask))
                )
            ),
            SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
        );
        if (skipInitial)
        {
            condition = SyntaxFactory.BinaryExpression(
                SyntaxKind.LogicalAndExpression,
                SyntaxFactory.BinaryExpression(
                    SyntaxKind.NotEqualsExpression,
                    SyntaxFactory.IdentifierName(indexVariableName),
                    SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
                ),
                condition
            );
        }

        return StatementEmitter.CreateIf(
            condition,
            StatementEmitter.CreateBlock(QueryEmitter.GenerateCancellationCheck())
        );
    }
}
