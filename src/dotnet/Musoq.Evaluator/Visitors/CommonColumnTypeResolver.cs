using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;

namespace Musoq.Evaluator.Visitors;

internal static class CommonColumnTypeResolver
{
    public static Type Resolve(
        string columnName,
        IReadOnlyList<Node> expressions,
        TextSpan errorSpan,
        CommonColumnTypeDiagnosticKind diagnosticKind
    )
    {
        var hasNull = expressions.Any(expression =>
            IsExplicitNullType(expression.ReturnType)
            || IsNullableValueType(SqlPredicateNullability.ResultType(expression))
        );
        var nonNullTypes = expressions
            .Select(expression => expression.ReturnType)
            .Where(type => !IsExplicitNullType(type))
            .OfType<Type>()
            .Select(StripNullable)
            .Distinct()
            .ToArray();

        if (nonNullTypes.Length == 0)
            return NullNode.NullType.Instance;

        Type columnType;
        if (nonNullTypes.Length == 1)
        {
            columnType = nonNullTypes[0];
        }
        else if (nonNullTypes.All(BinaryOperatorTypeRules.IsNumericType))
        {
            columnType = ResolveNumericColumnType(columnName, expressions, nonNullTypes, errorSpan, diagnosticKind);
        }
        else
        {
            throw CreateTypeFailure(
                CreateIncompatibleTypesMessage(columnName, nonNullTypes, diagnosticKind),
                columnName,
                nonNullTypes,
                FindIncompatibleTypesSpan(expressions, nonNullTypes[0], errorSpan),
                diagnosticKind,
                "incompatible-types"
            );
        }

        return hasNull && columnType.IsValueType ? MakeTypeNullable(columnType) : columnType;
    }

    public static bool IsExplicitNullType(Type? type)
    {
        return type is NullNode.NullType
            || string.Equals(type?.FullName, typeof(NullNode.NullType).FullName, StringComparison.Ordinal);
    }

    private static Type ResolveNumericColumnType(
        string columnName,
        IReadOnlyList<Node> expressions,
        IReadOnlyList<Type> types,
        TextSpan errorSpan,
        CommonColumnTypeDiagnosticKind diagnosticKind
    )
    {
        if (types.Contains(typeof(decimal)))
        {
            if (types.Any(IsFloatingPoint))
                throw CreateTypeFailure(
                    CreateDecimalFloatingPointMessage(columnName, diagnosticKind),
                    columnName,
                    types,
                    FindNumericConflictSpan(
                        expressions,
                        static type => type == typeof(decimal),
                        IsFloatingPoint,
                        errorSpan
                    ),
                    diagnosticKind,
                    "decimal-floating-point-mix"
                );

            return typeof(decimal);
        }

        if (types.Contains(typeof(double)))
            return typeof(double);

        if (types.Contains(typeof(float)))
            return typeof(float);

        if (types.Contains(typeof(ulong)))
        {
            if (types.Any(IsSignedInteger))
                throw CreateTypeFailure(
                    CreateUlongSignedMessage(columnName, diagnosticKind),
                    columnName,
                    types,
                    FindNumericConflictSpan(
                        expressions,
                        static type => type == typeof(ulong),
                        IsSignedInteger,
                        errorSpan
                    ),
                    diagnosticKind,
                    "ulong-signed-mix"
                );

            return typeof(ulong);
        }

        if (types.Contains(typeof(long)))
            return typeof(long);

        if (types.Contains(typeof(uint)))
            return typeof(uint);

        return typeof(int);
    }

    private static bool IsNullableValueType(Type? type)
    {
        return type != null && Nullable.GetUnderlyingType(type) != null;
    }

    private static ValuesSourceException CreateTypeFailure(
        string message,
        string columnName,
        IReadOnlyList<Type> types,
        TextSpan span,
        CommonColumnTypeDiagnosticKind diagnosticKind,
        string constraint
    )
    {
        return diagnosticKind == CommonColumnTypeDiagnosticKind.Values
            ? ValuesSourceDiagnostics.Error(
                message,
                span,
                ("constraint", constraint),
                ("field", columnName),
                ("actualTypes", string.Join(", ", types.Select(static type => type.Name)))
            )
            : new ValuesSourceException(message, span);
    }

    private static TextSpan FindIncompatibleTypesSpan(
        IReadOnlyList<Node> expressions,
        Type firstType,
        TextSpan fallback
    )
    {
        var startsNumeric = BinaryOperatorTypeRules.IsNumericType(firstType);
        foreach (var expression in expressions)
        {
            if (expression.ReturnType is not { } type || IsExplicitNullType(type))
                continue;

            type = StripNullable(type);
            if (type != firstType && (!startsNumeric || !BinaryOperatorTypeRules.IsNumericType(type)))
                return expression.HasSpan ? expression.Span : fallback;
        }

        return fallback;
    }

    private static TextSpan FindNumericConflictSpan(
        IReadOnlyList<Node> expressions,
        Func<Type, bool> isFirstType,
        Func<Type, bool> isSecondType,
        TextSpan fallback
    )
    {
        var foundFirst = false;
        var foundSecond = false;
        foreach (var expression in expressions)
        {
            if (expression.ReturnType is not { } type || IsExplicitNullType(type))
                continue;

            type = StripNullable(type);
            foundFirst |= isFirstType(type);
            foundSecond |= isSecondType(type);
            if (foundFirst && foundSecond)
                return expression.HasSpan ? expression.Span : fallback;
        }

        return fallback;
    }

    private static bool IsFloatingPoint(Type type) => type == typeof(float) || type == typeof(double);

    private static bool IsSignedInteger(Type type) =>
        type == typeof(sbyte) || type == typeof(short) || type == typeof(int) || type == typeof(long);

    private static string CreateIncompatibleTypesMessage(
        string columnName,
        IReadOnlyList<Type> types,
        CommonColumnTypeDiagnosticKind diagnosticKind
    )
    {
        var typeNames = string.Join(", ", types.Select(type => type.Name));
        return diagnosticKind switch
        {
            CommonColumnTypeDiagnosticKind.Values =>
                $"VALUES field '{columnName}' mixes incompatible types: {typeNames}. Use consistent literal types or explicit conversion functions.",
            CommonColumnTypeDiagnosticKind.Unpivot =>
                $"UNPIVOT value column '{columnName}' mixes incompatible types: {typeNames}. Use consistent expression types or explicit conversion functions.",
            _ => throw new ArgumentOutOfRangeException(nameof(diagnosticKind), diagnosticKind, null),
        };
    }

    private static string CreateDecimalFloatingPointMessage(
        string columnName,
        CommonColumnTypeDiagnosticKind diagnosticKind
    )
    {
        return diagnosticKind switch
        {
            CommonColumnTypeDiagnosticKind.Values =>
                $"VALUES field '{columnName}' cannot mix decimal with floating point values. Use decimal literals consistently or convert values explicitly.",
            CommonColumnTypeDiagnosticKind.Unpivot =>
                $"UNPIVOT value column '{columnName}' cannot mix decimal with floating point values. Use consistent numeric types or convert values explicitly.",
            _ => throw new ArgumentOutOfRangeException(nameof(diagnosticKind), diagnosticKind, null),
        };
    }

    private static string CreateUlongSignedMessage(string columnName, CommonColumnTypeDiagnosticKind diagnosticKind)
    {
        return diagnosticKind switch
        {
            CommonColumnTypeDiagnosticKind.Values =>
                $"VALUES field '{columnName}' cannot safely mix ulong with signed integer values. Use consistent unsigned suffixes or convert values explicitly.",
            CommonColumnTypeDiagnosticKind.Unpivot =>
                $"UNPIVOT value column '{columnName}' cannot safely mix ulong with signed integer values. Use consistent unsigned values or convert values explicitly.",
            _ => throw new ArgumentOutOfRangeException(nameof(diagnosticKind), diagnosticKind, null),
        };
    }
}
