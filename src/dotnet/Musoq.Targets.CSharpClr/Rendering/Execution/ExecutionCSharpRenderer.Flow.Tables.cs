using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private IEnumerable<StatementSyntax> RenderCreateTable(
        ExecutionCreateTable createTable,
        ExecutionRenderContext context
    )
    {
        if (TryGetFinalShapeSourceBuffer(createTable.Table.Name, context, out var finalShapeBuffer))
        {
            yield return CreateFinalShapeSourceBufferDeclaration(createTable, finalShapeBuffer, context);
            yield break;
        }

        if (TryGetColumnarStoredTableResult(createTable.Table.Name, context, out var columnarResult))
        {
            yield return CreateColumnarBufferDeclaration(createTable, columnarResult, context);
            yield break;
        }

        if (TryGetTypedRowBufferShape(createTable.Table.Name, context, out var rowShape))
        {
            yield return CreateTypedRowBufferDeclaration(createTable, rowShape.TypeName, context);
            yield break;
        }

        yield return CreateTypedRowBufferDeclaration(createTable, nameof(Musoq.Runtime.Tables.Row), context);
    }

    private LocalDeclarationStatementSyntax CreateColumnarBufferDeclaration(
        ExecutionCreateTable createTable,
        TypedStoredTableResult result,
        ExecutionRenderContext context
    )
    {
        var arguments =
            createTable.CapacityHint == null
                ? SyntaxFactory.ArgumentList()
                : CreateArgumentList(RenderCapacityHint(createTable.CapacityHint, context));
        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            createTable.Table.Name,
            SyntaxFactory
                .ObjectCreationExpression(
                    SyntaxFactory.IdentifierName(
                        ColumnarStoredTableSyntaxFactory.CreateBufferTypeName(result.TableIndex)
                    )
                )
                .WithArgumentList(arguments)
        );
    }

    private ExpressionStatementSyntax RenderEnsureTableCapacity(
        ExecutionEnsureTableCapacity ensureCapacity,
        ExecutionRenderContext context
    )
    {
        return CreateEnsureCapacityStatement(
            context.Session.ResultStream?.EmitRow.Accepts(ensureCapacity.Table.Name) == true
                ? context.Session.FinalShapeYieldSink!.BufferName!
                : ensureCapacity.Table.Name,
            RenderCapacityHint(ensureCapacity.CapacityHint, context)
        );
    }

    private LocalDeclarationStatementSyntax CreateTypedRowBufferDeclaration(
        ExecutionCreateTable createTable,
        string rowTypeName,
        ExecutionRenderContext context
    )
    {
        var listType = CreateListTypeSyntax(rowTypeName);
        var arguments =
            createTable.CapacityHint == null
                ? SyntaxFactory.ArgumentList()
                : CreateArgumentList(RenderCapacityHint(createTable.CapacityHint, context));

        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            createTable.Table.Name,
            SyntaxFactory.ObjectCreationExpression(listType).WithArgumentList(arguments)
        );
    }

    private LocalDeclarationStatementSyntax RenderCreateValuesRows(
        ExecutionCreateValuesRows valuesRows,
        ExecutionRenderContext context
    )
    {
        var rowCreations = valuesRows
            .Values.Select(row =>
                CreateObjectCreation(
                    valuesRows.RowShape.TypeName,
                    row.Select(
                            (value, index) =>
                                RenderRowConstructorValue(
                                    value.Value,
                                    valuesRows.RowShape.Fields[index].Type.RequireClrType(),
                                    context
                                )
                        )
                        .ToArray()
                )
            )
            .Cast<ExpressionSyntax>()
            .ToArray();

        var arrayType = SyntaxFactory
            .ArrayType(SyntaxFactory.ParseTypeName(valuesRows.RowShape.TypeName))
            .WithRankSpecifiers(
                SyntaxFactory.SingletonList(
                    SyntaxFactory.ArrayRankSpecifier(
                        SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                            SyntaxFactory.OmittedArraySizeExpression()
                        )
                    )
                )
            );
        var arrayCreation = SyntaxFactory
            .ArrayCreationExpression(arrayType)
            .WithInitializer(
                SyntaxFactory.InitializerExpression(
                    SyntaxKind.ArrayInitializerExpression,
                    SyntaxFactory.SeparatedList(rowCreations)
                )
            );

        return CreateLocalDeclaration(CreateVariableTypeSyntax(valuesRows.Rows), valuesRows.Rows.Name, arrayCreation);
    }
}
