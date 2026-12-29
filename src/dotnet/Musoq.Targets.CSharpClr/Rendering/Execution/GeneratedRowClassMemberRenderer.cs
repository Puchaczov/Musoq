using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Runtime.Tables;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static PropertyDeclarationSyntax CreateGeneratedRowCountProperty(int fieldCount)
    {
        return SyntaxFactory
            .PropertyDeclaration(
                SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.IntKeyword)),
                nameof(Row.Count)
            )
            .AddModifiers(
                SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                SyntaxFactory.Token(SyntaxKind.OverrideKeyword)
            )
            .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(CreateIntLiteral(fieldCount)))
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
    }

    private static IEnumerable<MemberDeclarationSyntax> CreateResultRowContractMembers(
        IReadOnlyList<FieldBinding> fields
    )
    {
        yield return CreateGeneratedRowCountProperty(fields.Count);
        yield return GeneratedRowColumnVisitation.Create(fields, GetGeneratedFieldName, CreateGeneratedFieldTypeSyntax);
        if (fields.Count >= GeneratedRowColumnVisitation.IndexedAccessThreshold)
            yield return GeneratedRowColumnVisitation.CreateIndexed(fields, CreateGeneratedFieldTypeSyntax);
        yield return GeneratedRowColumnVisitation.CreateRead(
            fields,
            GetGeneratedFieldName,
            CreateGeneratedFieldTypeSyntax
        );
    }

    private static ClassDeclarationSyntax CreateResultRowClass(
        string typeName,
        IEnumerable<MemberDeclarationSyntax> members
    )
    {
        return SyntaxFactory
            .ClassDeclaration(typeName)
            .AddModifiers(SyntaxFactory.Token(SyntaxKind.PrivateKeyword), SyntaxFactory.Token(SyntaxKind.SealedKeyword))
            .WithBaseList(
                SyntaxFactory.BaseList(
                    SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(
                        SyntaxFactory.SimpleBaseType(SyntaxFactory.IdentifierName(nameof(Row)))
                    )
                )
            )
            .WithMembers(SyntaxFactory.List(members));
    }
}
