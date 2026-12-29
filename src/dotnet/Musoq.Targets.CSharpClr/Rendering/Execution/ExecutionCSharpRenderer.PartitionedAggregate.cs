using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private sealed record PartitionGroup(
        AggregateGroupShape Shape,
        ExecutionVariable Group,
        ExecutionVariable Output,
        IReadOnlyList<ExecutionExpression> Keys
    );

    private static PartitionGroup GetPartitionGroup(ExecutionForEach loop, out ExecutionNode lookup)
    {
        lookup = loop.Body.Nodes.Single(node =>
            node
                is ExecutionGetOrAddSingleKeyAggregateGroup
                    or ExecutionGetOrAddValueTupleAggregateGroup
                    or ExecutionEnsureAggregateGroup
        );
        return lookup switch
        {
            ExecutionGetOrAddSingleKeyAggregateGroup single => new PartitionGroup(
                single.GroupShape,
                single.Group,
                single.GroupsToFinalize,
                [single.Key]
            ),
            ExecutionGetOrAddValueTupleAggregateGroup tuple => new PartitionGroup(
                tuple.GroupShape,
                tuple.Group,
                tuple.GroupsToFinalize,
                tuple.Keys
            ),
            ExecutionEnsureAggregateGroup global => new PartitionGroup(
                global.GroupShape,
                global.CurrentGroup,
                global.Groups,
                []
            ),
            _ => throw new InvalidOperationException("Missing aggregate group."),
        };
    }

    private (string Row, string Key, string Group) GetPartitionTypes(
        ExecutionForEach loop,
        PartitionGroup target,
        ExecutionRenderContext context
    )
    {
        var rowType = CreateVariableTypeSyntax(loop.Item).NormalizeWhitespace().ToFullString();
        var groupType = GetAggregateGroupTypeName(target.Shape, context);
        var keyType = KeyComponents(
            target.Keys.Select(key => CreateTypeSyntax(key.ReturnType).NormalizeWhitespace().ToFullString()),
            "int"
        );
        return (rowType, keyType, groupType);
    }

    private MemberDeclarationSyntax RenderPartitionOperations(
        ExecutionForEach loop,
        string name,
        ExecutionRenderContext context
    )
    {
        var target = GetPartitionGroup(loop, out var lookup);
        var (rowType, keyType, groupType) = GetPartitionTypes(loop, target, context);

        if (loop.IndexedSum is not null)
            return RenderIndexedIntegralSum(loop, name, target, context);

        var key = KeyComponents(
            target.Keys.Select(key =>
                RenderExpression(ResolvePartitionKey(key, loop.Body), context).NormalizeWhitespace().ToFullString()
            ),
            "0"
        );
        var arguments =
            target.Keys.Count == 1
                ? "__key"
                : string.Join(", ", Enumerable.Range(1, target.Keys.Count).Select(index => $"__key.Item{index}"));
        if (loop.PartitionedAggregate!.OrderedDouble)
        {
            var shared = loop.SharedUpdates!;
            var input = RenderExpression(shared.Input, context).NormalizeWhitespace().ToFullString();
            var updates = SyntaxFactory.Block(SharedNumericBody(shared, SyntaxFactory.IdentifierName("__value")));
            var countUpdates = loop
                .Body.Nodes.OfType<ExecutionAggregateSet>()
                .Where(set => AggregateInlinePolicy.Resolve(set.Accumulator.Kernel) == AggregateInlineKind.CountAll)
                .Select(set =>
                    CreateAggregateAccumulatorAccess(set.Group, set.Accumulator).NormalizeWhitespace().ToFullString()
                )
                .Select(state => $"{state}.Count = checked({state}.Count + __rows);");
            return SyntaxFactory.ParseMemberDeclaration(
                $$"""
                private readonly struct {{name}} : global::Musoq.Runtime.IOrderedDoubleOperations<{{rowType}}, {{keyType}}, {{groupType}}>
                {
                    public {{keyType}} ReadKey(scoped in {{rowType}} {{loop.Item.Name}}) => {{key}};
                    public double? ReadValue(scoped in {{rowType}} {{loop.Item.Name}}) => {{input}};
                    public {{groupType}} Create({{keyType}} __key) => new {{groupType}}({{arguments}});
                    public void Apply({{groupType}} {{target.Group.Name}}, scoped global::System.ReadOnlySpan<double> __values, long __rows)
                    {
                        {{string.Join("\n", countUpdates)}}
                        foreach (var __value in __values)
                            {{updates.NormalizeWhitespace().ToFullString()}}
                    }
                }
                """
            )!;
        }
        var body = RenderPartitionUpdates(loop, lookup, context);
        var reuse = loop.PartitionedAggregate.ReusePartialGroups;
        var contract = reuse ? $", global::Musoq.Runtime.IReusablePartitionGroups<{groupType}>" : string.Empty;
        var reset = reuse ? RenderPartialGroupReset(target.Shape, groupType) : string.Empty;
        return SyntaxFactory.ParseMemberDeclaration(
            $$"""
            private readonly struct {{name}} : global::Musoq.Runtime.IPartitionedAggregateOperations<{{rowType}}, {{keyType}}, {{groupType}}>{{contract}}
            {
                {{reset}}
                public {{keyType}} ReadKey(scoped in {{rowType}} {{loop.Item.Name}}) => {{key}};
                public {{groupType}} Create({{keyType}} __key) => new {{groupType}}({{arguments}});
                public bool Accumulate(scoped in {{rowType}} {{loop.Item.Name}}, {{groupType}} {{target.Group.Name}}, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
                    {{body.NormalizeWhitespace().ToFullString()}}
                public void Merge({{groupType}} __target, {{groupType}} __partial) => __target.MergeFrom(__partial);
            }
            """
        )!;
    }

    private static string RenderPartialGroupReset(AggregateGroupShape shape, string groupType)
    {
        var group = SyntaxFactory.IdentifierName("__state");
        var reset = SyntaxFactory.Block(
            shape.Accumulators.Select(field =>
                SyntaxFactory.ExpressionStatement(
                    CreateKernelStateResetInvocation(
                        field.Kernel.ResetMethod,
                        CreateAggregateAccumulatorAccess(group, field, false)
                    )
                )
            )
        );
        return $"public void ResetPartial({groupType} __state) {reset.NormalizeWhitespace().ToFullString()}";
    }

    private StatementSyntax RenderPartitionedAggregate(
        ExecutionForEach loop,
        StatementSyntax fallback,
        ExecutionRenderContext context
    )
    {
        var strategy = loop.PartitionedAggregate!;
        var rows = ((ExecutionRowStream)loop.Source).Variable.Name;
        var target = GetPartitionGroup(loop, out _);
        var (rowType, keyType, groupType) = GetPartitionTypes(loop, target, context);
        var operations = context.Session.PartitionOperations[loop];
        var sourceId = CreateStringLiteral(strategy.SourceId).ToFullString();
        var sourceVariable = CreateRowSourceVariableName(rows);
        if (loop.IndexedSum is { } indexed)
        {
            var indexedCall = SyntaxFactory.ParseExpression(
                $$"""
                global::Musoq.Runtime.IndexedIntegralSum<{{rowType}}, {{groupType}}>.TryRun(
                    {{sourceVariable}}, {{rows}}, __musoqProgressContext, token, {{sourceId}}, {{strategy.Degree}},
                    {{indexed.Modulus}}, {{target.Output.Name}}, new {{operations}}())
                """
            );
            return SyntaxFactory.IfStatement(
                SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, indexedCall),
                StatementEmitter.CreateBlock(fallback)
            );
        }
        var variableBytes = StringKeyBytes(target.Keys);
        var runtime = strategy.OrderedDouble ? "OrderedDoubleAggregate" : "PartitionedAggregate";
        var options = strategy.OrderedDouble
            ? ""
            : $"{(strategy.ProviderOwned ? "true" : "false")}, {(target.Keys.Count == 0 ? "true" : "false")}, ";
        var call = SyntaxFactory.ParseExpression(
            $$"""
            global::Musoq.Runtime.{{runtime}}<{{rowType}}, {{keyType}}, {{groupType}}>.TryRun(
                {{sourceVariable}}, {{rows}}, __musoqProgressContext, token, {{sourceId}}, {{strategy.Degree}},
                {{options}}{{strategy.GroupBytes}}L, {{variableBytes}}, {{target.Output.Name}},
                new {{operations}}())
            """
        );
        return SyntaxFactory.IfStatement(
            SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, call),
            StatementEmitter.CreateBlock(fallback)
        );
    }

    // Common subexpression elimination may hoist a shared column into the serial row body.
    // The key selector runs in its own scope, so read that stable column from its row.
    private static ExecutionExpression ResolvePartitionKey(ExecutionExpression key, ExecutionBlock body)
    {
        if (key is ExecutionVariableRead local)
            foreach (var node in body.Nodes)
                if (node is ExecutionLet binding && binding.Variable == local.Variable)
                    return binding.Value;
        return key;
    }

    private BlockSyntax RenderPartitionUpdates(
        ExecutionForEach loop,
        ExecutionNode lookup,
        ExecutionRenderContext context
    )
    {
        var shared = loop.SharedUpdates;
        var statements = new List<StatementSyntax>();
        foreach (var node in loop.Body.Nodes)
        {
            if (ReferenceEquals(node, lookup))
                continue;
            if (shared is not null)
            {
                if (node is ExecutionLet)
                    continue;
                if (node is ExecutionAggregateSet set && shared.Sets.Contains(set))
                {
                    if (ReferenceEquals(set, shared.Sets[0]))
                        statements.Add(RenderSharedNumericUpdates(shared, context));
                    continue;
                }
            }
            if (node is ExecutionAggregateSet { RequiresDecimalMergeProof: true, AccumulatorInput: { } input })
            {
                var value = RenderExpression(input, context).NormalizeWhitespace().ToFullString();
                statements.Add(SyntaxFactory.ParseStatement($"if (!__bounds.TryInclude({value})) return false;"));
            }
            statements.AddRange(RenderBlock(new ExecutionBlock([node]), context).Statements);
        }
        // Finish the entire row before reporting rejection. Serial replay uses the same callback
        // and ignores the speculative result, so even a leading NaN must update every accumulator.
        var checks = loop
            .Body.Nodes.OfType<ExecutionAggregateSet>()
            .Where(set => set.RejectNaNExtremum)
            .Select(set => $"!double.IsNaN({CreateAggregateAccumulatorAccess(set.Group, set.Accumulator)}.Value)")
            .ToArray();
        var valid = checks.Length == 0 ? "true" : string.Join(" && ", checks);
        statements.Add(SyntaxFactory.ParseStatement($"return {valid};"));
        return SyntaxFactory.Block(statements);
    }

    private static string StringKeyBytes(IReadOnlyList<ExecutionExpression> keys)
    {
        var lengths = new List<string>();
        for (var index = 0; index < keys.Count; index++)
        {
            if (keys[index].ReturnType.RequireClrType() != typeof(string))
                continue;
            var access = keys.Count == 1 ? "__key" : $"__key.Item{index + 1}";
            lengths.Add($"2L * ({access}?.Length ?? 0)");
        }
        return lengths.Count == 0 ? "null" : "static __key => " + string.Join(" + ", lengths);
    }

    private static string KeyComponents(IEnumerable<string> elements, string empty) =>
        elements.ToArray() switch
        {
            [] => empty,
            [var single] => single,
            var tuple => $"({string.Join(", ", tuple)})",
        };
}
