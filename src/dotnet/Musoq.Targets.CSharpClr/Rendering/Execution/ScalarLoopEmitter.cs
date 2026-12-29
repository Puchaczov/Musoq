using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static class ScalarLoopEmitter
{
    internal static StatementSyntax Guard(
        ExecutionVariable item,
        ExpressionSyntax sourceExpression,
        string? member,
        ExecutionNode operatorNode,
        List<StatementSyntax> bodyStatements
    )
    {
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

        if (member is not null)
        {
            var batch = SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                sourceExpression,
                SyntaxFactory.IdentifierName(member)
            );
            var loop = SyntaxFactory.ForEachStatement(
                SyntaxFactory.IdentifierName("var"),
                SyntaxFactory.Identifier(item.Name),
                batch,
                StatementEmitter.CreateBlock(bodyStatements)
            );
            bodyStatements = [loop];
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
}
