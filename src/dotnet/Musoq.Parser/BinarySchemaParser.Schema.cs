using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

/// <summary>
///     Parser for binary and text schema definitions.
///     Handles the interpretation schema syntax for defining data formats.
/// </summary>
public partial class SchemaParser
{
    private BinarySchemaNode ComposeBinarySchema()
    {
        var binaryToken = ConsumeAndGetToken(TokenType.Binary);
        return ComposeBinarySchemaBody(binaryToken.Span);
    }

    private BinarySchemaNode ComposeBinarySchemaBody(TextSpan schemaStartSpan = default)
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.BinarySchema, Current);
        var nameSpan = Current.Span;
        var name = ComposeIdentifierOrWord();
        var typeParameters = ComposeOptionalTypeParameters();
        var extends = ComposeOptionalExtends(out var extendsSpan);

        Consume(TokenType.LBracket);
        var fields = ComposeBinaryFieldList();
        var closingToken = ConsumeAndGetToken(TokenType.RBracket);

        ValidateBinaryFieldNames(fields);
        ValidateBinarySwitchSelectors(fields, extends is not null);

        var schema = new BinarySchemaNode(
            name,
            fields,
            extends,
            typeParameters,
            extendsSpan,
            GetSchemaComments(schemaStartSpan.Through(closingToken.Span))
        )
        {
            NameSpan = nameSpan,
        };

        return (BinarySchemaNode)schema.WithSpan(schemaStartSpan.Through(closingToken.Span));
    }

    private void ValidateBinaryFieldNames(IEnumerable<SchemaFieldNode> fields)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (string.Equals(field.Name, "_", StringComparison.Ordinal) || names.Add(field.Name))
                continue;

            throw new SyntaxException(
                $"Binary schema field '{field.Name}' is declared more than once.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ4008_DuplicateSchemaField,
                field.Span
            );
        }
    }

    private SchemaFieldNode[] ComposeBinaryFieldList()
    {
        var fields = new List<SchemaFieldNode>();

        while (Current.TokenType != TokenType.RBracket && Current.TokenType != TokenType.EndOfFile)
        {
            fields.Add(ComposeBinaryFieldOrComputed(fields));

            if (Current.TokenType == TokenType.Comma)
                Consume(TokenType.Comma);
            else if (Current.TokenType != TokenType.RBracket)
                throw new SyntaxException(
                    $"Expected ',' or '}}' after field definition, but found '{Current.TokenType}'",
                    _lexer.AlreadyResolvedQueryPart
                );
        }

        return fields.ToArray();
    }

    private SchemaFieldNode ComposeBinaryFieldOrComputed(IReadOnlyList<SchemaFieldNode> precedingFields)
    {
        var nameToken = Current;
        var name = ComposeIdentifierOrWord();
        Consume(TokenType.Colon);

        if (Current.TokenType == TokenType.At && PeekNextTokenType() == TokenType.Integer)
            throw new SyntaxException(
                $"Put the field type before the offset modifier, for example '{name}: byte[1] at 0'.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2001_UnexpectedToken,
                Current.Span
            );

        if (Current.TokenType == TokenType.Equality)
        {
            Consume(TokenType.Equality);
            var expression = ComposeExpression();
            return (ComputedFieldNode)new ComputedFieldNode(name, expression).WithSpan(nameToken.Span);
        }

        var startsWithCompletedField =
            !IsTypeKeyword(Current.TokenType)
            && precedingFields.Any(field => field.Name.Equals(IdentifierSpelling(Current), StringComparison.Ordinal));
        if (startsWithCompletedField || IsComputedFieldStart())
        {
            var expression = ComposeExpression();
            return (ComputedFieldNode)new ComputedFieldNode(name, expression).WithSpan(nameToken.Span);
        }

        var typeAnnotation = ComposeTypeAnnotation(name);

        var valueValidation = ComposeOptionalFieldValueValidation(typeAnnotation, name);
        var atOffset = ComposeOptionalAtOffset();
        var whenCondition = ComposeOptionalWhenCondition();
        var constraint = ComposeOptionalConstraint();
        EnsureFieldValueValidationOrdering(name);

        return (FieldDefinitionNode)
            new FieldDefinitionNode(
                name,
                typeAnnotation,
                constraint,
                atOffset,
                whenCondition,
                valueValidation
            ).WithSpan(nameToken.Span);
    }

    private bool IsComputedFieldStart()
    {
        if (Current.TokenType == TokenType.LeftParenthesis && IsGroupedBinaryTypeStart())
            return false;
        if (Current.TokenType is TokenType.Case or TokenType.Not or TokenType.Null or TokenType.Function)
            return true;
        if (IsTypeKeyword(Current.TokenType))
            return false;

        if (Current.TokenType == TokenType.Switch)
            return false;

        if (Current.TokenType == TokenType.Substream)
            return false;

        if (Current.TokenType is TokenType.Identifier or TokenType.Word)
        {
            var value = Current.Value.ToUpperInvariant();
            if (
                value
                is "BYTE"
                    or "SBYTE"
                    or "SHORT"
                    or "USHORT"
                    or "INT"
                    or "UINT"
                    or "LONG"
                    or "ULONG"
                    or "FLOAT"
                    or "DOUBLE"
                    or "STRING"
                    or "BITS"
                    or "ALIGN"
            )
                return false;

            var nextType = PeekNextTokenType();
            if (
                nextType
                is TokenType.LittleEndian
                    or TokenType.BigEndian
                    or TokenType.LeftSquareBracket
                    or TokenType.Less
                    or TokenType.At
                    or TokenType.Check
                    or TokenType.When
                    or TokenType.Repeat
                    or TokenType.Comma
                    or TokenType.RBracket
            )
                return false;

            if (MatchValidationKeyword(_tokens.Peek(1)) is not null)
                return false;

            return true;
        }

        if (
            Current.TokenType
            is TokenType.Integer
                or TokenType.Decimal
                or TokenType.LeftParenthesis
                or TokenType.Hyphen
                or TokenType.True
                or TokenType.False
                or TokenType.StringLiteral
                or TokenType.HexadecimalInteger
                or TokenType.BinaryInteger
                or TokenType.OctalInteger
        )
            return true;

        if (AllowedKeywordTokenTypes.Contains(Current.TokenType))
        {
            var nextType = PeekNextTokenType();
            if (
                nextType
                is TokenType.LittleEndian
                    or TokenType.BigEndian
                    or TokenType.LeftSquareBracket
                    or TokenType.Less
                    or TokenType.At
                    or TokenType.Check
                    or TokenType.When
                    or TokenType.Repeat
                    or TokenType.Comma
                    or TokenType.RBracket
            )
                return false;

            if (MatchValidationKeyword(_tokens.Peek(1)) is not null)
                return false;

            return true;
        }

        return false;
    }
}
