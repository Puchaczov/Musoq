using System.Linq;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Plugins;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// For positive divisors where d divides m, (x % m) % d == x % d, including negative x.
// The numeric remainder also determines its invariant, unformatted decimal representation.
internal sealed record IndexedIntegralSumPlan(int Modulus, int[] Divisors)
{
    internal static IndexedIntegralSumPlan? Match(IrExpression[] keys, AggregateBinding[] bindings)
    {
        if (keys.Length == 0 || !IsCheckedLongSum(bindings))
            return null;

        var divisors = new int[keys.Length];
        ColumnRef? input = null;
        for (var index = 0; index < keys.Length; index++)
        {
            if (!ExpressionStabilityAnalyzer.IsStable(keys[index]))
                return null;
            var key = UnwrapInvariantConversion(keys[index]);
            if (
                key
                    is not BinaryOp
                    {
                        Kind: BinaryOpKind.Modulo,
                        Left: ColumnRef column,
                        Right: Literal { Value: int divisor }
                    }
                || divisor <= 0
                || !IsSignedInteger(column.ReturnType)
                || !IsSignedInteger(key.ReturnType)
            )
                return null;
            if (input is not null && input != column)
                return null;
            input = column;
            divisors[index] = divisor;
        }

        var modulus = divisors.Max();
        return divisors.All(d => modulus % d == 0) ? new(modulus, divisors) : null;
    }

    private static IrExpression UnwrapInvariantConversion(IrExpression key) =>
        key is MethodCall { Method.Name: nameof(ToString), Arguments: [var argument] } call
        && call.Method.DeclaringType == typeof(LibraryBase)
            ? argument
            : key;

    private static bool IsSignedInteger(Type type) =>
        type == typeof(long?) || type == typeof(long) || type == typeof(int?) || type == typeof(int);

    private static bool IsCheckedLongSum(AggregateBinding[] bindings) =>
        bindings
            is [
                {
                    FilterPredicate: null,
                    ParentDepth: 0,
                    Kernel: { } kernel,
                    SetArguments: [Literal, ColumnRef { Stability: ColumnStability.Stable } input]
                },
            ]
        && kernel.KernelType == typeof(SumAggregateKernel<long>)
        && (Nullable.GetUnderlyingType(input.ReturnType) ?? input.ReturnType) == typeof(long);
}
