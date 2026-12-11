using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Planning;

internal sealed partial class ByteBufferFlowPlanner
{
    private ByteBufferFlowBindings AnalyzeOrdinary(
        PhysicalNode node,
        FlowScope scope,
        ByteBufferFlowBindings correlated
    )
    {
        if (node is PhysicalInterpretSourceNode interpret)
            return AnalyzeInterpret(interpret, correlated);
        if (node is PhysicalPropertySourceNode property && TryObserveCardinality(property, correlated))
            return ByteBufferFlowBindings.Source(property.OutputSchema, property.Alias);
        if (node is PhysicalSchemaScanNode scan)
        {
            foreach (var argument in scan.Arguments)
                Observe(argument, correlated);
            return ByteBufferFlowBindings.Source(
                scan.OutputSchema,
                scan.Alias,
                identifyExternalBuffers: registry is not null
            );
        }
        var input = ByteBufferFlowBindings.Merge(node.Children.Select(child => Analyze(child, scope, correlated)));
        var expressions = node switch
        {
            PhysicalFilterNode filter => [filter.Predicate],
            PhysicalHavingFilterNode filter => [filter.Predicate],
            PhysicalQualifyFilterNode filter => [filter.Predicate],
            PhysicalSortNode sort => sort.Keys.Select(key => key.Expression),
            PhysicalTopNNode top => top.Keys.Select(key => key.Expression),
            PhysicalTopOffsetNode top => top.Keys.Select(key => key.Expression),
            PhysicalHashJoinNode join => join
                .BuildKeys.Concat(join.ProbeKeys)
                .Concat(join.Residual is { } residual ? [residual] : []),
            PhysicalNestedLoopJoinNode join => join.OnPredicate is { } predicate ? [predicate] : [],
            PhysicalSkipNode or PhysicalTakeNode or PhysicalMaterializeNode => [],
            _ => null as System.Collections.Generic.IEnumerable<IrExpression>,
        };
        if (expressions is null)
        {
            input.RequireComplete();
            correlated.RequireComplete();
            return new ByteBufferFlowBindings();
        }
        foreach (var expression in expressions)
            Observe(expression, input, allowFieldLength: node is PhysicalFilterNode);
        return input;
    }

    private ByteBufferFlowBindings AnalyzeInterpret(PhysicalInterpretSourceNode source, ByteBufferFlowBindings input)
    {
        if (
            source.Arguments[0] is ColumnRef buffer
            && buffer.ReturnType == typeof(byte[])
            && source.Kind
                is not (InterpretSourceKind.Parse or InterpretSourceKind.TryParse or InterpretSourceKind.PartialParse)
        )
        {
            var maximum =
                source.Kind == InterpretSourceKind.InterpretAt ? null : bounds?.MaximumBytes(source.SchemaName);
            Require(
                buffer,
                input,
                maximum.HasValue ? ByteBufferRequirement.Prefix(maximum.Value) : ByteBufferRequirement.Complete
            );
        }
        else
            Observe(source.Arguments[0], input);
        foreach (var argument in source.Arguments.Skip(1))
            Observe(argument, input);
        _interpretSources++;
        var output = ByteBufferFlowBindings.Source(source.OutputSchema, source.Alias);
        var captures = InterpretationFieldReaderPlan
            .CaptureSchema(source, registry)
            ?.Fields.ToDictionary(field => field.Name, field => field.CaptureGroups, StringComparer.OrdinalIgnoreCase);
        System.Collections.Generic.ICollection<string> candidates = captures is null
            ? InterpretationFieldReaderPlan.EligibleFields(source, registry, _cardinality.Count > 0)
            : captures.Keys;
        if (candidates.Count > 0)
        {
            var fields = candidates.ToDictionary(
                name => name,
                name =>
                {
                    var value = new ByteBufferFlowValue(_values.Count, null)
                    {
                        UnusedCaptures = captures?[name].ToHashSet(StringComparer.OrdinalIgnoreCase),
                    };
                    _values.Add(value);
                    return value;
                },
                StringComparer.OrdinalIgnoreCase
            );
            foreach (var child in InterpretationFieldReaderPlan.IndependentChildren(source, registry))
                fields[child] = ByteBufferFlowValue.External;
            output.BindParsedFields(source.Alias, fields);
            _parsedFields.Add(source, fields);
        }
        _boundaries.Add(source, new(input, output, []));
        return output;
    }
}
