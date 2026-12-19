using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static partial class ChunkedLoopSyntaxFactory
{
    private static bool TryCreateFastPathItemType(ExecutionVariable item, out TypeSyntax itemType)
    {
        if (item.Type.RequireClrType() != typeof(object) || !string.IsNullOrWhiteSpace(item.GeneratedRowTypeName))
        {
            itemType = CreateVariableTypeSyntax(item);
            return true;
        }

        itemType = SyntaxFactory.IdentifierName("object");
        return false;
    }

    // Keep each SQL call site unique in the iterator. Duplicating the body for storage
    // specializations also duplicates provider diagnostics and the iterator suspension points.
    private static StatementSyntax CreateProjectionChunkLoop(
        TypeSyntax itemType,
        string chunk,
        string index,
        Func<ExpressionSyntax, string, List<StatementSyntax>> createBody
    )
    {
        var view = CreateIdentifierCandidate($"{chunk}View", 0);
        var storage = CreateIdentifierCandidate($"{chunk}Storage", 0);
        var offset = CreateIdentifierCandidate($"{chunk}Offset", 0);
        var array = CreateIdentifierCandidate($"{chunk}Array", 0);
        var item = SyntaxFactory.ParseExpression(
            $"({array} != null ? {array}[{offset} + {index}] : {storage}[{offset} + {index}])"
        );
        return StatementEmitter.CreateBlock(
            SyntaxFactory.ParseStatement($"var {view} = {chunk} as {CreateRowChunkTypeSyntax(itemType)};"),
            SyntaxFactory.ParseStatement($"var {storage} = {view} is null ? {chunk} : {view}.Source;"),
            SyntaxFactory.ParseStatement($"var {offset} = {view} is null ? 0 : {view}.Offset;"),
            SyntaxFactory.ParseStatement($"var {array} = {storage} as {CreateArrayTypeSyntax(itemType)};"),
            CreateChunkIndexLoop(
                index,
                CreateMemberAccess(chunk, "Count"),
                StatementEmitter.CreateBlock(createBody(item, index))
            )
        );
    }
}
