using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private MemberDeclarationSyntax RenderIndexedIntegralSum(
        ExecutionForEach loop,
        string name,
        PartitionGroup target,
        ExecutionRenderContext context
    )
    {
        var strategy = loop.IndexedSum!;
        var input = IndexedSumInput.Resolve(loop) ?? throw new InvalidOperationException("Missing indexed sum fields.");
        var (rowType, _, groupType) = GetPartitionTypes(loop, target, context);
        var key = RenderExpression(input.Key, context).NormalizeWhitespace().ToFullString();
        var value = RenderExpression(input.Value, context).NormalizeWhitespace().ToFullString();
        var group = target.Group.Name;
        var state = CreateAggregateAccumulatorAccess(target.Group, input.Set.Accumulator)
            .NormalizeWhitespace()
            .ToFullString();
        var keys = target.Keys.Select(
            (expression, index) =>
            {
                var divisor = strategy.Divisors[index];
                var remainder = divisor == strategy.Modulus ? "__key" : $"(__key % {divisor})";
                if (expression.ReturnType.ResolveClrType() == typeof(string))
                    return $"{remainder}?.ToString(global::System.Globalization.CultureInfo.InvariantCulture)";
                var type = CreateTypeSyntax(expression.ReturnType).NormalizeWhitespace().ToFullString();
                return $"({type}){remainder}";
            }
        );

        return SyntaxFactory.ParseMemberDeclaration(
            $$"""
            private readonly struct {{name}} : global::Musoq.Runtime.IIndexedIntegralSumOperations<{{rowType}}, {{groupType}}>
            {
                public int? ReadKey(scoped in {{rowType}} {{loop.Item.Name}}) => (int?)({{key}} % {{strategy.Modulus}});
                public long? ReadValue(scoped in {{rowType}} {{loop.Item.Name}}) => {{value}};
                public {{groupType}} Create(int? __key, long? __sum)
                {
                    var {{group}} = new {{groupType}}({{string.Join(", ", keys)}});
                    {{state}}.HasValue = __sum.HasValue;
                    {{state}}.Value = __sum.GetValueOrDefault();
                    return {{group}};
                }
            }
            """
        )!;
    }
}
