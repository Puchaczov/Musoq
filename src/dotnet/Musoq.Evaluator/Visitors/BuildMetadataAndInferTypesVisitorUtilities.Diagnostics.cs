using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.TemporarySchemas;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

/// <summary>
///     Utility methods extracted from BuildMetadataAndInferTypesVisitor to improve maintainability and testability.
/// </summary>
public static partial class BuildMetadataAndInferTypesVisitorUtilities
{
    internal static ISchemaTable CreateEmptyTable()
    {
        return new DynamicTable([]);
    }

    internal static void PrepareAndThrowUnknownColumnExceptionMessage(
        string identifier,
        ISchemaColumn[] columns,
        TextSpan span = default
    )
    {
        var library = new TransitionLibrary();
        var candidates = new StringBuilder();

        var candidatesColumns = columns
            .Where(col =>
                library.Soundex(col.ColumnName) == library.Soundex(identifier)
                || library.LevenshteinDistance(col.ColumnName, identifier) < 3
            )
            .ToArray();

        for (var i = 0; i < candidatesColumns.Length - 1; i++)
        {
            var candidate = candidatesColumns[i];
            candidates.Append(candidate.ColumnName);
            candidates.Append(", ");
        }

        if (candidatesColumns.Length > 0)
        {
            candidates.Append(candidatesColumns[^1].ColumnName);

            throw new UnknownColumnOrAliasException(
                identifier,
                $"Did you mean to use [{candidates}]?",
                span,
                candidatesColumns.Select(static column => column.ColumnName)
            );
        }

        throw new UnknownColumnOrAliasException(identifier, string.Empty, span);
    }

    internal static void PrepareAndThrowUnknownPropertyExceptionMessage(
        string identifier,
        PropertyInfo[] properties,
        TextSpan span = default
    )
    {
        var library = new TransitionLibrary();
        var candidates = new StringBuilder();

        var candidatesProperties = properties
            .Where(prop =>
                library.Soundex(prop.Name) == library.Soundex(identifier)
                || library.LevenshteinDistance(prop.Name, identifier) < 3
            )
            .ToArray();

        for (var i = 0; i < candidatesProperties.Length - 1; i++)
        {
            var candidate = candidatesProperties[i];
            candidates.Append(candidate.Name);
            candidates.Append(", ");
        }

        if (candidatesProperties.Length > 0)
        {
            candidates.Append(candidatesProperties[^1].Name);

            throw new UnknownPropertyException(
                identifier,
                $"Did you mean to use [{candidates}]?",
                span,
                candidatesProperties.Select(static property => property.Name)
            );
        }

        throw new UnknownPropertyException(identifier, "unknown", span);
    }

    internal static bool IsInterpretFunction(string functionName)
    {
        return functionName.Equals("Interpret", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("Parse", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("TryInterpret", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("TryParse", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("PartialInterpret", StringComparison.OrdinalIgnoreCase)
            || functionName.Equals("PartialParse", StringComparison.OrdinalIgnoreCase);
    }

    internal static QuerySyntaxException MissingInterpretationSchemaParameter(
        string functionName,
        ArgsListNode args,
        TextSpan? methodSpan
    )
    {
        var requiresOffset = functionName.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase);
        var legacySchemaIndex = requiresOffset ? 2 : 1;
        var valueArguments = requiresOffset ? "data, offset" : "data";
        if (args.Args.Length > legacySchemaIndex)
        {
            var schemaArgument = args.Args[legacySchemaIndex];
            var schemaName = schemaArgument switch
            {
                StringNode literal => literal.Value,
                WordNode word => word.Value,
                _ => null,
            };
            if (schemaName != null)
                return new QuerySyntaxException(
                    $"Passing the schema name as an argument to {functionName} is no longer supported. Move it into angle brackets, as in {functionName}<{schemaName}>({valueArguments}).",
                    schemaArgument.SpanOrEmpty()
                );
        }

        return new QuerySyntaxException(
            $"{functionName} requires a schema type parameter. Use {functionName}<Schema>({valueArguments}).",
            methodSpan is { } span ? new TextSpan(span.End, 0) : args.Span,
            DiagnosticCode.MQ2002_MissingToken
        );
    }

    internal static bool IsInterpretOrParseFunction(string methodName)
    {
        return methodName.Equals("Interpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("Parse", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("TryInterpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("TryParse", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("PartialInterpret", StringComparison.OrdinalIgnoreCase)
            || methodName.Equals("PartialParse", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool AreSameMethod(MethodInfo left, MethodInfo right)
    {
        return left.Module.Equals(right.Module) && left.MetadataToken == right.MetadataToken;
    }

    internal static Type[] GetArgumentTypes(ArgsListNode args)
    {
        var argTypes = new Type[args.Args.Length];

        for (var i = 0; i < args.Args.Length; i++)
            argTypes[i] = ScalarArgumentTypeMetadata.Resolve(args.Args[i]) ?? typeof(object);

        return argTypes;
    }

    internal static string? ExtractSchemaNameFromArgs(ArgsListNode args, string? functionName = null)
    {
        var schemaArgIndex = functionName?.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase) == true ? 2 : 1;

        if (args.Args.Length <= schemaArgIndex)
            throw new InvalidOperationException(
                $"Interpret function '{functionName ?? "unknown"}' requires at least {schemaArgIndex + 1} arguments, got {args.Args.Length}."
            );

        var schemaArg = args.Args[schemaArgIndex];

        if (schemaArg is StringNode stringNode)
            return stringNode.Value;

        if (schemaArg is WordNode wordNode)
            return wordNode.Value;

        if (schemaArg is IdentifierNode identifierNode)
            throw new InvalidOperationException(
                $"Schema name '{identifierNode.Name}' must be quoted. Use '{functionName ?? "Parse"}(source, \'{identifierNode.Name}\')' instead of '{functionName ?? "Parse"}(source, {identifierNode.Name})'."
            );

        throw new InvalidOperationException(
            $"Expected schema name as a quoted string at argument index {schemaArgIndex}, got {schemaArg?.GetType().Name ?? "null"}."
        );
    }

    private static readonly FrozenDictionary<string, string> DialectColumnHints = new[] { "TOP", "FIRST", "LIMIT" }
        .ToDictionary(
            keyword => keyword,
            keyword =>
                $"Musoq does not support {keyword}. Use TAKE after the FROM clause instead. "
                + "Example: SELECT Name FROM #schema.method() alias TAKE 5",
            StringComparer.OrdinalIgnoreCase
        )
        .ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    internal static string? GetDialectColumnHint(string identifier)
    {
        return DialectColumnHints.GetValueOrDefault(identifier);
    }
}
