using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using AggregateRefRewriter = Musoq.Evaluator.IR.Expressions.AggregateRefRewriter;
using IrExpressionPrinter = Musoq.Evaluator.IR.Expressions.IrExpressionPrinter;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private static LoweringAttempt<ExecutionExpression> CreateAggregateFinalCall(
        string? identifier,
        AggregateFinalizationContext context
    )
    {
        return TryResolveAggregateBinding(identifier, context.BindingsByIdentifier, out var binding)
            ? CreateAggregateFinalCall(binding, context)
            : LoweringAttempt<ExecutionExpression>.Unsupported(
                $"Execution IR {context.AggregateKind} final expression lowering cannot bind aggregate reference '{identifier}'."
            );
    }

    private static LoweringAttempt<ExecutionExpression> CreateAggregateFinalCall(
        AggregateBinding binding,
        AggregateFinalizationContext context
    )
    {
        var arguments = ConvertAggregateArguments(
            binding.GetArguments,
            new Dictionary<string, RowShape>(StringComparer.OrdinalIgnoreCase)
        );
        var accumulator = TryResolveTypedAggregateFinalAccumulator(binding, context.TypedAccumulators);
        if (accumulator == null)
        {
            return LoweringAttempt<ExecutionExpression>.Unsupported(
                $"Execution IR {context.AggregateKind} final expression lowering requires typed aggregate kernel metadata for aggregate '{binding.Identifier}'."
            );
        }

        return LoweringAttempt<ExecutionExpression>.Built(
            new ExecutionAggregateCall(
                context.Group,
                binding.GetMethod,
                arguments,
                binding.GetMethod.ReturnType,
                accumulator,
                binding.DisplayName
            )
        );
    }

    private static int? TryGetGroupKeyExpressionIndex(IrExpression expression, AggregateFinalizationGroupKeys groupKeys)
    {
        if (groupKeys.Names.Count == 0)
            return null;

        var identity = IrExpressionPrinter.PrintForBinding(expression);
        for (var index = 0; index < groupKeys.Names.Count; index++)
        {
            if (
                string.Equals(
                    identity,
                    IrExpressionPrinter.PrintForBinding(groupKeys.Expressions[index]),
                    StringComparison.Ordinal
                )
            )
                return index;
        }

        // Rewritten grouped projections can address an expression by its generated output name.
        // Match those names only after checking all of the actual grouping expressions.
        var label = IrExpressionPrinter.PrintBindingLabel(expression);
        var column = expression as ColumnRef;
        for (var index = 0; index < groupKeys.Names.Count; index++)
        {
            var name = groupKeys.Names[index];
            if (label == name || column?.ColumnName == name)
                return index;
            if (
                column != null
                && groupKeys.Expressions[index] is not ColumnRef
                && label == IrExpressionPrinter.PrintBindingLabel(groupKeys.Expressions[index])
            )
                return index;
        }
        return null;
    }

    private static ProjectedField[]? SelectAggregateOutputFields(ProjectedField[] fields, AggregateBinding[] bindings)
    {
        if (fields.Length == bindings.Length)
            return NormalizeProjectedFieldIndexes(fields);

        if (fields.Length < bindings.Length)
            return null;

        return NormalizeProjectedFieldIndexes(fields[^bindings.Length..]);
    }

    private static ProjectedField[] NormalizeProjectedFieldIndexes(ProjectedField[] fields)
    {
        return fields.Select((field, index) => field with { OutputIndex = index }).ToArray();
    }

    private static Dictionary<string, AggregateBinding> CreateAggregateBindingsMap(
        IReadOnlyList<AggregateBinding> bindings
    )
    {
        var bindingsByIdentifier = new Dictionary<string, AggregateBinding>(StringComparer.Ordinal);
        var ambiguousKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var binding in bindings)
        {
            AddAggregateBindingKey(bindingsByIdentifier, ambiguousKeys, binding.Identifier, binding);
            AddAggregateBindingKey(
                bindingsByIdentifier,
                ambiguousKeys,
                AggregateRefRewriter.NormalizeIdentifier(binding.Identifier),
                binding
            );
            AddAggregateBindingKey(bindingsByIdentifier, ambiguousKeys, binding.ColumnName, binding);
            AddAggregateBindingKey(
                bindingsByIdentifier,
                ambiguousKeys,
                AggregateRefRewriter.NormalizeIdentifier(binding.ColumnName),
                binding
            );
        }

        return bindingsByIdentifier;
    }

    private static void AddAggregateBindingKey(
        Dictionary<string, AggregateBinding> bindingsByIdentifier,
        HashSet<string> ambiguousKeys,
        string? key,
        AggregateBinding binding
    )
    {
        if (string.IsNullOrWhiteSpace(key) || ambiguousKeys.Contains(key))
            return;

        if (!bindingsByIdentifier.TryGetValue(key, out var existing))
        {
            bindingsByIdentifier[key] = binding;
            return;
        }

        if (ReferenceEquals(existing, binding))
            return;

        bindingsByIdentifier.Remove(key);
        ambiguousKeys.Add(key);
    }

    private static bool TryResolveProjectedAggregate(
        IrExpression expression,
        IReadOnlyList<AggregateBinding> bindings,
        IReadOnlyDictionary<string, AggregateBinding> bindingsByIdentifier,
        out AggregateBinding binding
    )
    {
        binding = null!;
        if (bindings.Count == 0)
            return false;

        switch (expression)
        {
            case AggregateRef aggregateRef:
                return TryResolveAggregateBinding(aggregateRef.Identifier, bindingsByIdentifier, out binding);
            case ColumnRef columnRef:
                return TryResolveAggregateBinding(columnRef.ColumnName, bindingsByIdentifier, out binding);
            case MethodCall methodCall:
                var rawIdentifier = GetRawAggregateIdentifier(methodCall);
                if (TryResolveAggregateBinding(rawIdentifier, bindingsByIdentifier, out binding))
                    return true;

                var identifier = AggregateRefRewriter.ExtractIdentifier(methodCall);
                if (
                    !string.Equals(identifier, rawIdentifier, StringComparison.OrdinalIgnoreCase)
                    && TryResolveAggregateBinding(identifier, bindingsByIdentifier, out binding)
                )
                {
                    return true;
                }

                var matchingBindings = bindings
                    .Where(candidate => IsAggregateMethodCallCompatible(methodCall, candidate))
                    .ToArray();
                if (matchingBindings.Length == 1)
                {
                    binding = matchingBindings[0];
                    return true;
                }

                break;
        }

        return false;
    }

    private static bool IsAggregateMethodCallCompatible(MethodCall methodCall, AggregateBinding binding)
    {
        if (methodCall.Method == binding.GetMethod)
            return true;

        if (!string.Equals(methodCall.Method.Name, binding.GetMethod.Name, StringComparison.Ordinal))
            return false;

        if (AggregateRefRewriter.IsAggregateMethod(methodCall.Method))
            return true;

        if (string.IsNullOrWhiteSpace(methodCall.Alias))
            return false;

        var identifier = AggregateRefRewriter.ExtractIdentifier(methodCall);
        if (string.IsNullOrWhiteSpace(identifier))
            return false;

        if (
            MatchesAggregateBindingIdentifier(identifier, binding.Identifier)
            || MatchesAggregateBindingIdentifier(identifier, binding.ColumnName)
        )
        {
            return true;
        }

        return identifier.StartsWith($"{binding.GetMethod.Name}(", StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesAggregateBindingIdentifier(string? identifier, string? bindingIdentifier)
    {
        var normalizedIdentifier = AggregateRefRewriter.NormalizeIdentifier(identifier);
        var normalizedBindingIdentifier = AggregateRefRewriter.NormalizeIdentifier(bindingIdentifier);

        return !string.IsNullOrWhiteSpace(normalizedIdentifier)
            && !string.IsNullOrWhiteSpace(normalizedBindingIdentifier)
            && string.Equals(normalizedIdentifier, normalizedBindingIdentifier, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryResolveAggregateBinding(
        string? identifier,
        IReadOnlyDictionary<string, AggregateBinding> bindingsByIdentifier,
        out AggregateBinding binding
    )
    {
        if (!string.IsNullOrWhiteSpace(identifier) && bindingsByIdentifier.TryGetValue(identifier, out binding!))
            return true;

        var normalized = AggregateRefRewriter.NormalizeIdentifier(identifier);
        if (!string.IsNullOrWhiteSpace(normalized) && bindingsByIdentifier.TryGetValue(normalized, out binding!))
            return true;

        binding = null!;
        return false;
    }
}
