using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.IR.Execution.Facts;
using Musoq.Runtime.Tables;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private IEnumerable<StatementSyntax> CreateDerivedTableStatements(
        ExecutionVariable target,
        ExecutionCapacityHint? capacityHint,
        ExecutionRenderContext context
    )
    {
        yield return CreateDerivedTableDeclaration(target, context);

        if (capacityHint is not null)
            yield return CreateEnsureCapacityStatement(target.Name, RenderCapacityHint(capacityHint, context));
    }

    private IEnumerable<StatementSyntax> CreateTablePostOperationCopyStatements(
        ExecutionTablePostOperationMetadata operation,
        string rowsVariableName,
        ExecutionRenderContext context
    )
    {
        foreach (var statement in CreateDerivedTableStatements(operation.Target, operation.CapacityHint, context))
        {
            yield return statement;
        }

        yield return CreateCopyRowsLoop(rowsVariableName, operation.Target.Name);
    }

    private LocalDeclarationStatementSyntax CreateDerivedTableDeclaration(
        ExecutionVariable target,
        ExecutionRenderContext context
    )
    {
        var typeName = TryGetTypedRowBufferShape(target.Name, context, out var shape) ? shape.TypeName : nameof(Row);
        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            target.Name,
            SyntaxFactory
                .ObjectCreationExpression(CreateListTypeSyntax(typeName))
                .WithArgumentList(SyntaxFactory.ArgumentList())
        );
    }

    private static ForEachStatementSyntax CreateCopyRowsLoop(string rowsVariableName, string tableName)
    {
        const string rowVariableName = "copiedRow";

        return StatementEmitter.CreateForeach(
            rowVariableName,
            SyntaxFactory.IdentifierName(rowsVariableName),
            StatementEmitter.CreateBlock(
                CreateRowBufferAddStatement(tableName, SyntaxFactory.IdentifierName(rowVariableName))
            )
        );
    }

    private static ExpressionStatementSyntax CreateEnsureCapacityStatement(string tableName, ExpressionSyntax capacity)
    {
        var ensureCapacityInvocation = SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName(tableName),
                    SyntaxFactory.IdentifierName(nameof(List<Row>.EnsureCapacity))
                )
            )
            .WithArgumentList(CreateArgumentList(capacity));

        return SyntaxFactory.ExpressionStatement(ensureCapacityInvocation);
    }

    private ExpressionSyntax RenderCapacityHint(ExecutionCapacityHint capacityHint, ExecutionRenderContext context)
    {
        return capacityHint switch
        {
            ExecutionConstantCapacityHint constant => SyntaxFactory.LiteralExpression(
                SyntaxKind.NumericLiteralExpression,
                SyntaxFactory.Literal(constant.Capacity)
            ),
            ExecutionVariableCapacityHint variable => SyntaxFactory.IdentifierName(variable.Capacity.Name),
            ExecutionCollectionCountCapacityHint { UsePartitionCount: true } partitions =>
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName(partitions.Collection.Name),
                    SyntaxFactory.IdentifierName("PartitionCount")
                ),
            ExecutionCollectionCountCapacityHint collection => CreateBufferCountExpression(collection.Collection),
            ExecutionTryGetNonEnumeratedCountCapacityHint enumerable => CreateTryGetNonEnumeratedCountCapacityRead(
                enumerable.Collection.Name,
                enumerable.CountVariableName
            ),
            ExecutionStoredTableCountCapacityHint storedTable => CreateStoredTableCountRead(
                storedTable.TableIndex,
                context
            ),
            ExecutionTakeCapacityHint take => CreateMathInvocation(
                nameof(Math.Min),
                CreateCollectionCountRead(take.Collection.Name),
                SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(take.Count))
            ),
            ExecutionSkipCapacityHint skip => CreateMathInvocation(
                nameof(Math.Max),
                SyntaxFactory.BinaryExpression(
                    SyntaxKind.SubtractExpression,
                    CreateCollectionCountRead(skip.Collection.Name),
                    SyntaxFactory.LiteralExpression(
                        SyntaxKind.NumericLiteralExpression,
                        SyntaxFactory.Literal(skip.Count)
                    )
                ),
                SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
            ),
            ExecutionSkipTakeCapacityHint skipTake => CreateMathInvocation(
                nameof(Math.Min),
                CreateMathInvocation(
                    nameof(Math.Max),
                    SyntaxFactory.BinaryExpression(
                        SyntaxKind.SubtractExpression,
                        CreateCollectionCountRead(skipTake.Collection.Name),
                        SyntaxFactory.LiteralExpression(
                            SyntaxKind.NumericLiteralExpression,
                            SyntaxFactory.Literal(skipTake.SkipCount)
                        )
                    ),
                    SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
                ),
                SyntaxFactory.LiteralExpression(
                    SyntaxKind.NumericLiteralExpression,
                    SyntaxFactory.Literal(skipTake.TakeCount)
                )
            ),
            _ => throw UnsupportedShape.Of($"Capacity hint {capacityHint.GetType().Name}"),
        };
    }

    private static ConditionalExpressionSyntax CreateTryGetNonEnumeratedCountCapacityRead(
        string collectionName,
        string countVariableName
    )
    {
        return SyntaxFactory.ConditionalExpression(
            SyntaxFactory
                .InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(collectionName),
                        SyntaxFactory.IdentifierName(nameof(Enumerable.TryGetNonEnumeratedCount))
                    )
                )
                .WithArgumentList(
                    SyntaxFactory.ArgumentList(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory
                                .Argument(
                                    SyntaxFactory.DeclarationExpression(
                                        SyntaxFactory.IdentifierName("var"),
                                        SyntaxFactory.SingleVariableDesignation(
                                            SyntaxFactory.Identifier(countVariableName)
                                        )
                                    )
                                )
                                .WithRefKindKeyword(SyntaxFactory.Token(SyntaxKind.OutKeyword))
                        )
                    )
                ),
            SyntaxFactory.IdentifierName(countVariableName),
            SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))
        );
    }

    private static MemberAccessExpressionSyntax CreateCollectionCountRead(string collectionName)
    {
        return SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxFactory.IdentifierName(collectionName),
            SyntaxFactory.IdentifierName("Count")
        );
    }

    private ExpressionSyntax CreateStoredTableCountRead(int tableIndex, ExecutionRenderContext context)
    {
        if (TryGetTypedStoredTableResult(tableIndex, context, out _))
        {
            return SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                CreateCteRowResultSlotAccess(tableIndex),
                SyntaxFactory.IdentifierName("Count")
            );
        }

        return SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            CreateStoredTableRead(tableIndex),
            SyntaxFactory.IdentifierName("Count")
        );
    }

    private static InvocationExpressionSyntax CreateMathInvocation(
        string methodName,
        params ExpressionSyntax[] arguments
    )
    {
        return SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName(nameof(Math)),
                    SyntaxFactory.IdentifierName(methodName)
                )
            )
            .WithArgumentList(CreateArgumentList(arguments));
    }
}
