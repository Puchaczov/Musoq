using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;
using Musoq.Runtime.Tables;

namespace Musoq.Targets.CSharpClr.Rendering.CodeGeneration;

internal static class LegacyCodeGenerationSyntaxFactory
{
    public static ExpressionSyntax CreateColumnCreation(ExecutionColumnMetadataField field) =>
        ExecutionSyntaxFactory.CreateColumnCreation(field);

    public static ArrayCreationExpressionSyntax CreateArrayCreation(
        string elementTypeName,
        IEnumerable<ExpressionSyntax> expressions
    )
    {
        return SyntaxFactory
            .ArrayCreationExpression(
                SyntaxFactory
                    .ArrayType(SyntaxFactory.ParseTypeName(elementTypeName))
                    .WithRankSpecifiers(
                        SyntaxFactory.SingletonList(
                            SyntaxFactory.ArrayRankSpecifier(
                                SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                                    SyntaxFactory.OmittedArraySizeExpression()
                                )
                            )
                        )
                    )
            )
            .WithInitializer(
                SyntaxFactory.InitializerExpression(
                    SyntaxKind.ArrayInitializerExpression,
                    SyntaxFactory.SeparatedList(expressions)
                )
            );
    }

    public static TypeSyntax CreateTypeSyntax(Type type)
    {
        if (DynamicEntityBoundary.IsDynamicMetaObjectProvider(type))
            return SyntaxFactory.IdentifierName("dynamic");

        return SyntaxFactory.ParseTypeName(Musoq.Runtime.RuntimeTypeNames.GetCastableType(type));
    }

    private static TypeSyntax CreateTypeOfTypeSyntax(Type type)
    {
        return DynamicEntityBoundary.IsDynamicMetaObjectProvider(type)
            ? CreateTypeSyntax(typeof(object))
            : CreateTypeSyntax(type);
    }

    private static LiteralExpressionSyntax CreateStringLiteral(string value)
    {
        return SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(value));
    }
}
