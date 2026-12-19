using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private IReadOnlyList<StatementSyntax> RenderFinalShapeParallelFilterProjectLoop(
        ExecutionParallelFilterProjectLoop parallelProject,
        FinalShapeYieldSink sink,
        ExecutionRenderContext context
    )
    {
        var projectedShapeName = "__musoqProjectedShape";
        var output = StatementEmitter.CreateBlock(
            CreateFinalShapeOutputStatement(SyntaxFactory.IdentifierName(projectedShapeName), context)
        );
        var stream = CreateFinalShapeParallelProjectionInvocation(
            parallelProject,
            CreateParallelSourceChunks(
                parallelProject.SourceRows,
                RenderExpression(parallelProject.SourceRows, context)
            ),
            sink.ShapeTypeName,
            context
        );
        return [StatementEmitter.CreateForeach(projectedShapeName, stream, output)];
    }

    internal static ExpressionSyntax CreateParallelSourceChunks(ExecutionExpression source, ExpressionSyntax rows) =>
        source is ExecutionStoredTableRows
            ? SyntaxFactory.ImplicitArrayCreationExpression(
                SyntaxFactory.InitializerExpression(
                    SyntaxKind.ArrayInitializerExpression,
                    SyntaxFactory.SingletonSeparatedList(rows)
                )
            )
            : rows;

    private InvocationExpressionSyntax CreateFinalShapeParallelProjectionInvocation(
        ExecutionParallelFilterProjectLoop parallelProject,
        ExpressionSyntax rows,
        string shapeTypeName,
        ExecutionRenderContext context
    )
    {
        return SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName(nameof(TypedProjectionRows)),
                    SyntaxFactory
                        .GenericName(nameof(TypedProjectionRows.ProjectChunkedOptionalValuesParallel))
                        .WithTypeArgumentList(
                            SyntaxFactory.TypeArgumentList(
                                SyntaxFactory.SeparatedList([
                                    CreateVariableTypeSyntax(parallelProject.Source),
                                    SyntaxFactory.ParseTypeName(shapeTypeName),
                                ])
                            )
                        )
                )
            )
            .WithArgumentList(
                CreateArgumentList(
                    rows,
                    SyntaxFactory.LiteralExpression(
                        SyntaxKind.NumericLiteralExpression,
                        SyntaxFactory.Literal(parallelProject.MaxDegreeOfParallelism)
                    ),
                    CreateFinalShapeParallelProjectionProjector(parallelProject, shapeTypeName, context),
                    SyntaxFactory.IdentifierName("token")
                )
            );
    }

    private ParenthesizedLambdaExpressionSyntax CreateFinalShapeParallelProjectionProjector(
        ExecutionParallelFilterProjectLoop parallelProject,
        string shapeTypeName,
        ExecutionRenderContext context
    )
    {
        return CreateParallelProjectionProjector(
            parallelProject,
            appendRow => CreateFinalShapeCreation(shapeTypeName, appendRow, context),
            context
        );
    }
}
