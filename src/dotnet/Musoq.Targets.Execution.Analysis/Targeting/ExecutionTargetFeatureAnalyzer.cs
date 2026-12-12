using System;
using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Execution;
using Musoq.Evaluator.IR.Execution.Facts;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Runtime;

namespace Musoq.Targets.Execution.Analysis;

internal static class ExecutionTargetFeatureAnalyzer
{
    public static ExecutionTargetFeatureReport Analyze(ExecutionPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var sink = new FeatureSink();
        foreach (var shape in ExecutionSubqueryPlans.SelfAndDescendants(plan).SelectMany(static scope => scope.Shapes))
            AddShape(shape, sink);

        foreach (
            var node in ExecutionSubqueryPlans
                .SelfAndDescendants(plan)
                .SelectMany(static scope => ExecutionIrAnalysis.FlattenNodes(scope.Body))
        )
            AddNode(node, sink);

        foreach (
            var expression in ExecutionSubqueryPlans
                .SelfAndDescendants(plan)
                .SelectMany(static scope => ExecutionIrAnalysis.FlattenExpressions(scope.Body))
        )
            AddExpression(expression, sink);

        return new ExecutionTargetFeatureReport(sink.Features);
    }

    private static void AddNode(ExecutionNode node, FeatureSink sink)
    {
        foreach (var variable in ExecutionNodeFacts.GetDeclaredVariables(node))
            sink.AddType(variable.Type.Descriptor);

        switch (node)
        {
            case ExecutionSourceScan source:
                sink.AddSource("scan");
                sink.AddType(source.Source.Type.Descriptor);
                sink.AddType(source.Rows.Type.Descriptor);
                if (source.Binding.SourceType != null)
                    sink.AddType(source.Binding.SourceType.Descriptor);
                AddFields(source.Binding.Fields, sink);
                if (source.Binding.QueryRowSourceTransfer is { } transfer)
                {
                    sink.Add(
                        ExecutionTargetFeatureKind.QueryRowSourceAccess,
                        $"query-row-source:{transfer.Carrier}:{transfer.Lifetime}:{transfer.ShapeFingerprint}",
                        $"{transfer.Carrier}:{transfer.Lifetime}:{transfer.ShapeFingerprint}"
                    );
                    foreach (var field in transfer.Fields)
                    {
                        sink.AddType(field.FieldType.Descriptor);
                        if (field.ComputedProjection is { } computed)
                            foreach (var expression in ExecutionSourceComputedProjection.Nodes(computed.Expression))
                                sink.AddType(expression.ResultType.Descriptor);
                    }
                }
                break;
            case ExecutionInterpretSource interpret:
                sink.AddSource("interpret");
                sink.AddType(interpret.Rows.Type.Descriptor);
                break;
            case ExecutionEnumerableSource enumerable:
                sink.AddSource("enumerable");
                sink.AddType(enumerable.Rows.Type.Descriptor);
                sink.AddType(enumerable.EnumerableType.Descriptor);
                break;
            case ExecutionComputePluginWindow plugin:
                sink.AddCallable(plugin.SqlDeclaration.Descriptor);
                break;
        }
    }

    private static void AddShape(RowShape shape, FeatureSink sink)
    {
        foreach (var field in shape.Fields)
            sink.AddField(field);

        if (shape is GeneratedRowShape generatedRow)
        {
            foreach (var context in generatedRow.Contexts)
                sink.AddField(context);
        }
    }

    private static void AddFields(IEnumerable<FieldBinding> fields, FeatureSink sink)
    {
        foreach (var field in fields)
            sink.AddField(field);
    }

    private static void AddExpression(ExecutionExpression expression, FeatureSink sink)
    {
        sink.AddType(expression.ReturnType.Descriptor);

        switch (expression)
        {
            case ExecutionLiteral literal:
                sink.Add(
                    ExecutionTargetFeatureKind.ConstantKind,
                    ConstantId(literal.Value.Kind),
                    literal.Value.Kind.ToString()
                );
                if (literal.Value.EnumType != null)
                    sink.AddType(literal.Value.EnumType.Descriptor);
                if (literal.Value.ClrOnlyType != null)
                    sink.AddType(literal.Value.ClrOnlyType.Descriptor);
                break;
            case ExecutionStringConcatenation:
                sink.Add(
                    ExecutionTargetFeatureKind.BinaryOperation,
                    BinaryId(BinaryOpKind.SqlStringConcatenate),
                    BinaryOpKind.SqlStringConcatenate.ToString()
                );
                break;
            case ExecutionBinary binary:
                sink.Add(ExecutionTargetFeatureKind.BinaryOperation, BinaryId(binary.Kind), binary.Kind.ToString());
                break;
            case ExecutionUnary unary:
                sink.Add(ExecutionTargetFeatureKind.UnaryOperation, UnaryId(unary.Kind), unary.Kind.ToString());
                break;
            case ExecutionStrictCast cast:
                sink.Add(
                    ExecutionTargetFeatureKind.StrictCastTarget,
                    $"strict-cast:{cast.ReturnType.Descriptor.StableName}",
                    cast.TargetTypeName
                );
                break;
            case ExecutionMethodCall methodCall:
                sink.AddCallable(methodCall.Method.Descriptor);
                break;
            case ExecutionAggregateCall aggregateCall:
                sink.AddCallable(aggregateCall.Method.Descriptor);
                break;
            case ExecutionStringMatch stringMatch:
                sink.Add(
                    ExecutionTargetFeatureKind.StringMatchKind,
                    $"string-match-kind:{ToStableToken(stringMatch.Kind.ToString())}",
                    stringMatch.Kind.ToString()
                );
                sink.Add(
                    ExecutionTargetFeatureKind.StringMatchComparison,
                    $"string-match-comparison:{ToStableToken(stringMatch.Comparison.ToString())}",
                    stringMatch.Comparison.ToString()
                );
                break;
            case ExecutionPrepareLikeMatcher prepareLike:
                AddLikeMatcherStrategy(sink, "prepare", "Prepare");
                AddStringMatchComparison(sink, prepareLike.Comparison);
                break;
            case ExecutionPreparedLikeMatch:
                AddLikeMatcherStrategy(sink, "prepared-match", "PreparedMatch");
                break;
            case ExecutionDynamicLikeMatch dynamicLike:
                AddLikeMatcherStrategy(sink, "dynamic-match", "DynamicMatch");
                AddStringMatchComparison(sink, dynamicLike.Comparison);
                break;
            case ExecutionLikeMatcherCacheSlot:
                AddLikeMatcherStrategy(sink, "cache-slot", "CacheSlot");
                break;
            case ExecutionPrepareRLikeMatcher:
                AddRLikeMatcherStrategy(sink, "prepare", "Prepare");
                break;
            case ExecutionPreparedRLikeMatch:
                AddRLikeMatcherStrategy(sink, "prepared-match", "PreparedMatch");
                break;
            case ExecutionDynamicRLikeMatch:
                AddRLikeMatcherStrategy(sink, "dynamic-match", "DynamicMatch");
                break;
            case ExecutionRLikeMatcherCacheSlot:
                AddRLikeMatcherStrategy(sink, "cache-slot", "CacheSlot");
                break;
        }
    }

    private static void AddLikeMatcherStrategy(FeatureSink sink, string stableToken, string detail) =>
        sink.Add(ExecutionTargetFeatureKind.LikeMatcherStrategy, $"like-matcher-strategy:{stableToken}", detail);

    private static void AddRLikeMatcherStrategy(FeatureSink sink, string stableToken, string detail) =>
        sink.Add(ExecutionTargetFeatureKind.RLikeMatcherStrategy, $"rlike-matcher-strategy:{stableToken}", detail);

    private static void AddStringMatchComparison(FeatureSink sink, ExecutionStringMatchComparison comparison) =>
        sink.Add(
            ExecutionTargetFeatureKind.StringMatchComparison,
            $"string-match-comparison:{ToStableToken(comparison.ToString())}",
            comparison.ToString()
        );

    private static string ConstantId(ExecutionConstantKind kind) => $"constant:{ToStableToken(kind.ToString())}";

    private static string BinaryId(BinaryOpKind kind) => $"binary:{ToStableToken(kind.ToString())}";

    private static string UnaryId(UnaryOpKind kind) => $"unary:{ToStableToken(kind.ToString())}";

    private static string ToStableToken(string value)
    {
        return string.Concat(
            value.Select(
                (character, index) =>
                    index > 0 && char.IsUpper(character)
                        ? $"-{char.ToLowerInvariant(character)}"
                        : char.ToLowerInvariant(character).ToString()
            )
        );
    }

    private sealed class FeatureSink
    {
        private readonly HashSet<ExecutionTargetFeature> _features = [];

        public IEnumerable<ExecutionTargetFeature> Features => _features;

        public void Add(ExecutionTargetFeatureKind kind, string stableId, string detail) =>
            _features.Add(new ExecutionTargetFeature(kind, stableId, detail));

        public void AddSource(string sourceKind) =>
            Add(ExecutionTargetFeatureKind.SourceKind, $"source:{sourceKind}", sourceKind);

        public void AddField(FieldBinding field)
        {
            AddType(field.Type.Descriptor);
            if (field.PublicType != null)
                AddType(field.PublicType.Descriptor);

            foreach (var modifier in field.ReadModifiers.Keys)
                Add(ExecutionTargetFeatureKind.ReadModifier, $"read-modifier:{modifier}", modifier);
        }

        public void AddCallable(ExecutionPortableCallableDescriptor callable)
        {
            Add(ExecutionTargetFeatureKind.Callable, $"callable:{callable.StableName}", callable.DisplayName);
            Add(
                ExecutionTargetFeatureKind.CallableKind,
                $"callable-kind:{ToStableToken(callable.Kind.ToString())}",
                callable.Kind.ToString()
            );
            if (callable.DeclaringType != null)
                AddType(callable.DeclaringType);
            if (callable.ReturnType != null)
                AddType(callable.ReturnType);
            foreach (var parameter in callable.ParameterTypes.Concat(callable.GenericArguments))
                AddType(parameter);
        }

        public void AddType(ExecutionPortableTypeDescriptor type)
        {
            Add(
                ExecutionTargetFeatureKind.TypePortability,
                $"type-portability:{ToStableToken(type.Portability.ToString())}",
                type.Portability.ToString()
            );
            if (type.Container != null)
            {
                Add(
                    ExecutionTargetFeatureKind.Container,
                    $"container:{ToStableToken(type.Container.Kind.ToString())}",
                    type.Container.Kind.ToString()
                );
            }

            if (string.Equals(type.StableName, "host-opaque:dynamic-object", StringComparison.Ordinal))
                Add(ExecutionTargetFeatureKind.DynamicValue, "dynamic:host-opaque", type.DisplayName);

            foreach (var argument in type.Arguments)
                AddType(argument);
            foreach (var field in type.Fields)
                AddType(field.Type);
        }
    }
}
