using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.IR.Optimization.Execution;

internal static partial class ExpressionCseSubstitution
{
    public static ExecutionNode ReplaceSupportedNodeExpressions(
        ExecutionNode node,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return node switch
        {
            ExecutionAppendRow appendRow => appendRow with
            {
                Values = appendRow
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
            },
            ExecutionAppendRecord appendRecord => appendRecord with
            {
                Values = appendRecord
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
            },
            ExecutionCreateGeneratedRow createRow => createRow with
            {
                Values = createRow
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
                Contexts = createRow.Contexts.Select(context => Replace(context, variablesBySignature)).ToArray(),
                ContextLayout = Replace(createRow.ContextLayout, variablesBySignature),
            },
            ExecutionCreateHashPayload payload => payload with
            {
                Values = payload
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
            },
            ExecutionHashAdd hashAdd => hashAdd with { Key = Replace(hashAdd.Key, variablesBySignature) },
            ExecutionHashProbe hashProbe => hashProbe with { Key = Replace(hashProbe.Key, variablesBySignature) },
            ExecutionKeySetAdd keySetAdd => keySetAdd with { Key = Replace(keySetAdd.Key, variablesBySignature) },
            ExecutionKeySetProbe keySetProbe => keySetProbe with
            {
                Key = Replace(keySetProbe.Key, variablesBySignature),
            },
            ExecutionGetOrAddSingleKeyAggregateGroup getOrAdd => getOrAdd with
            {
                Key = Replace(getOrAdd.Key, variablesBySignature),
            },
            ExecutionGetOrAddValueTupleAggregateGroup getOrAdd => getOrAdd with
            {
                Keys = getOrAdd.Keys.Select(key => Replace(key, variablesBySignature)).ToArray(),
            },
            ExecutionAggregateSet aggregateSet => aggregateSet with
            {
                Arguments = aggregateSet
                    .Arguments.Select(argument => Replace(argument, variablesBySignature))
                    .ToArray(),
                FilterPredicate =
                    aggregateSet.FilterPredicate == null
                        ? null
                        : Replace(aggregateSet.FilterPredicate, variablesBySignature),
                AccumulatorInput =
                    aggregateSet.AccumulatorInput == null
                        ? null
                        : Replace(aggregateSet.AccumulatorInput, variablesBySignature),
            },
            ExecutionAggregateCapturedValueSet capturedValueSet => capturedValueSet with
            {
                Value = Replace(capturedValueSet.Value, variablesBySignature),
            },
            ExecutionCreateAsOfIndex asOfIndex => asOfIndex with
            {
                Candidates = Replace(asOfIndex.Candidates, variablesBySignature),
                EqualityKeys = asOfIndex
                    .EqualityKeys.Select(key =>
                        key with
                        {
                            Left = Replace(key.Left, variablesBySignature),
                            Right = Replace(key.Right, variablesBySignature),
                        }
                    )
                    .ToArray(),
                CandidateKey = Replace(asOfIndex.CandidateKey, variablesBySignature),
                TieBreak = Replace(asOfIndex.TieBreak, variablesBySignature),
            },
            ExecutionAsOfProbe asOfProbe => asOfProbe with
            {
                Candidates = Replace(asOfProbe.Candidates, variablesBySignature),
                EqualityKeys = asOfProbe
                    .EqualityKeys.Select(key =>
                        key with
                        {
                            Left = Replace(key.Left, variablesBySignature),
                            Right = Replace(key.Right, variablesBySignature),
                        }
                    )
                    .ToArray(),
                ProbeKey = Replace(asOfProbe.ProbeKey, variablesBySignature),
                CandidateKey = Replace(asOfProbe.CandidateKey, variablesBySignature),
                TieBreak = Replace(asOfProbe.TieBreak, variablesBySignature),
            },
            ExecutionCreateRangeIndex rangeIndex => rangeIndex with
            {
                Candidates = Replace(rangeIndex.Candidates, variablesBySignature),
                CandidateKey = ReplaceRangeSelector(rangeIndex.CandidateKey, rangeIndex, variablesBySignature),
                PartitionKeys = rangeIndex
                    .PartitionKeys?.Select(key =>
                        key with
                        {
                            Right = ReplaceRangeSelector(key.Right, rangeIndex, variablesBySignature),
                        }
                    )
                    .ToArray(),
            },
            ExecutionRangeProbe rangeProbe => rangeProbe with
            {
                ProbeKey = Replace(rangeProbe.ProbeKey, variablesBySignature),
                PartitionKeys = rangeProbe
                    .PartitionKeys?.Select(key => key with { Left = Replace(key.Left, variablesBySignature) })
                    .ToArray(),
            },
            ExecutionRecursiveCteAppend recursiveAppend => recursiveAppend with
            {
                AppendRow = (ExecutionAppendRow)ReplaceSupportedNodeExpressions(
                    recursiveAppend.AppendRow,
                    variablesBySignature
                ),
            },
            ExecutionComputeRankingWindow ranking => ranking with
            {
                PartitionKey = ReplaceOptional(ranking.PartitionKey, variablesBySignature),
                OrderKeys = Replace(ranking.OrderKeys, variablesBySignature),
            },
            ExecutionComputeOffsetWindow offset => offset with
            {
                PartitionKey = ReplaceOptional(offset.PartitionKey, variablesBySignature),
                OrderKeys = Replace(offset.OrderKeys, variablesBySignature),
                Value = Replace(offset.Value, variablesBySignature),
                Offset = Replace(offset.Offset, variablesBySignature),
                DefaultValue = Replace(offset.DefaultValue, variablesBySignature),
            },
            ExecutionComputePluginWindow plugin => plugin with
            {
                PartitionKey = ReplaceOptional(plugin.PartitionKey, variablesBySignature),
                OrderKeys = Replace(plugin.OrderKeys, variablesBySignature),
                Value = Replace(plugin.Value, variablesBySignature),
                Arguments = plugin.Arguments.Select(argument => Replace(argument, variablesBySignature)).ToArray(),
            },
            ExecutionWindowAggregateKernel kernel => kernel with
            {
                PartitionKey = ReplaceOptional(kernel.PartitionKey, variablesBySignature),
                OrderKeys = Replace(kernel.OrderKeys, variablesBySignature),
                Value = Replace(kernel.Value, variablesBySignature),
            },
            _ => node,
        };
    }

    public static ExecutionBlock ReplaceAggregateBlockExpressions(
        ExecutionBlock block,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return new ExecutionBlock(
            block.Nodes.Select(node => ReplaceAggregateNodeExpressions(node, variablesBySignature)).ToArray()
        );
    }

    public static ExecutionExpression Replace(
        ExecutionExpression expression,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        if (
            ExecutionExpressionCseFacts.IsWorthHoistingExpression(expression)
            && variablesBySignature.TryGetValue(ExecutionExpressionFingerprint.ForHoist(expression), out var variable)
        )
        {
            return new ExecutionVariableRead(variable) { InterpretationShape = expression.InterpretationShape };
        }

        return expression switch
        {
            ExecutionByteBufferSnapshot or ExecutionByteBufferOperation => ByteBufferExpressionRewrite.Children(
                expression,
                child => Replace(child, variablesBySignature)
            ),
            ExecutionStringConcatenation concatenation => concatenation with
            {
                Expressions = concatenation.Expressions.Select(value => Replace(value, variablesBySignature)).ToArray(),
            },
            ExecutionBinary binary => binary with
            {
                Left = Replace(binary.Left, variablesBySignature),
                Right = Replace(binary.Right, variablesBySignature),
            },
            ExecutionUnary unary => unary with { Operand = Replace(unary.Operand, variablesBySignature) },
            ExecutionMethodCall methodCall => methodCall with
            {
                Arguments = methodCall.Arguments.Select(argument => Replace(argument, variablesBySignature)).ToArray(),
                InjectedSource =
                    methodCall.InjectedSource == null ? null : Replace(methodCall.InjectedSource, variablesBySignature),
            },
            ExecutionMethodTargetReuseCandidate candidate => candidate with
            {
                MethodCall = (ExecutionMethodCall)Replace(candidate.MethodCall, variablesBySignature),
            },
            ExecutionStrictCast strictCast => strictCast with
            {
                Expression = Replace(strictCast.Expression, variablesBySignature),
            },
            ExecutionUnionMemberRead union => union with { Receiver = Replace(union.Receiver, variablesBySignature) },
            ExecutionMemberRead memberRead => memberRead with
            {
                Receiver = Replace(memberRead.Receiver, variablesBySignature),
            },
            ExecutionArrayAccess arrayAccess => arrayAccess with
            {
                Index = Replace(arrayAccess.Index, variablesBySignature),
            },
            ExecutionIsNullCheck isNull => isNull with
            {
                Expression = Replace(isNull.Expression, variablesBySignature),
            },
            ExecutionInCheck inCheck => inCheck with
            {
                Expression = Replace(inCheck.Expression, variablesBySignature),
                Values = inCheck.Values.Select(value => Replace(value, variablesBySignature)).ToArray(),
            },
            ExecutionCollectionInCheck collectionInCheck => ReplaceCollectionInCheck(
                collectionInCheck,
                variablesBySignature
            ),
            ExecutionPatternMatch patternMatch => patternMatch with
            {
                Expression = Replace(patternMatch.Expression, variablesBySignature),
                Pattern = Replace(patternMatch.Pattern, variablesBySignature),
            },
            ExecutionStringMatch stringMatch => stringMatch with
            {
                Input = Replace(stringMatch.Input, variablesBySignature),
            },
            ExecutionPrepareLikeMatcher prepareLike => prepareLike with
            {
                Pattern = Replace(prepareLike.Pattern, variablesBySignature),
            },
            ExecutionPreparedLikeMatch preparedLike => preparedLike with
            {
                Input = Replace(preparedLike.Input, variablesBySignature),
                Matcher = Replace(preparedLike.Matcher, variablesBySignature),
            },
            ExecutionDynamicLikeMatch dynamicLike => dynamicLike with
            {
                Input = Replace(dynamicLike.Input, variablesBySignature),
                Pattern = Replace(dynamicLike.Pattern, variablesBySignature),
                CacheSlot = Replace(dynamicLike.CacheSlot, variablesBySignature),
            },
            ExecutionPrepareRLikeMatcher prepareRLike => prepareRLike with
            {
                Pattern = Replace(prepareRLike.Pattern, variablesBySignature),
            },
            ExecutionPreparedRLikeMatch preparedRLike => preparedRLike with
            {
                Input = Replace(preparedRLike.Input, variablesBySignature),
                Matcher = Replace(preparedRLike.Matcher, variablesBySignature),
            },
            ExecutionDynamicRLikeMatch dynamicRLike => dynamicRLike with
            {
                Input = Replace(dynamicRLike.Input, variablesBySignature),
                Pattern = Replace(dynamicRLike.Pattern, variablesBySignature),
                CacheSlot = Replace(dynamicRLike.CacheSlot, variablesBySignature),
            },
            ExecutionBetween between => between with
            {
                Expression = Replace(between.Expression, variablesBySignature),
                Low = Replace(between.Low, variablesBySignature),
                High = Replace(between.High, variablesBySignature),
            },
            ExecutionCaseWhen caseWhen => caseWhen with
            {
                Branches = caseWhen
                    .Branches.Select(branch => new ExecutionCaseWhenBranch(
                        Replace(branch.Condition, variablesBySignature),
                        Replace(branch.Result, variablesBySignature)
                    ))
                    .ToArray(),
                ElseExpression =
                    caseWhen.ElseExpression == null ? null : Replace(caseWhen.ElseExpression, variablesBySignature),
            },
            ExecutionCoalesce coalesce => coalesce with
            {
                Expressions = coalesce.Expressions.Select(value => Replace(value, variablesBySignature)).ToArray(),
            },
            ExecutionValueTupleKey valueTupleKey => valueTupleKey with
            {
                Parts = valueTupleKey.Parts.Select(part => Replace(part, variablesBySignature)).ToArray(),
            },
            ExecutionAggregateCall aggregateCall => aggregateCall with
            {
                Arguments = aggregateCall
                    .Arguments.Select(argument => Replace(argument, variablesBySignature))
                    .ToArray(),
            },
            _ => expression,
        };
    }

    private static ExecutionExpression? ReplaceOptional(
        ExecutionExpression? expression,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return expression == null ? null : Replace(expression, variablesBySignature);
    }

    private static IReadOnlyList<ExecutionWindowOrderKey> Replace(
        IReadOnlyList<ExecutionWindowOrderKey> orderKeys,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return orderKeys
            .Select(key => key with { Expression = Replace(key.Expression, variablesBySignature) })
            .ToArray();
    }

    private static ExecutionAsOfTieBreak? Replace(
        ExecutionAsOfTieBreak? tieBreak,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return tieBreak == null ? null : tieBreak with { Key = Replace(tieBreak.Key, variablesBySignature) };
    }

    private static ExecutionExpression ReplaceRangeSelector(
        ExecutionExpression selector,
        ExecutionCreateRangeIndex index,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    ) =>
        ExecutionExpressionCseFacts.IsIndependentOfRangeCandidate(selector, index)
            ? Replace(selector, variablesBySignature)
            : selector;

    private static ExecutionNode ReplaceAggregateNodeExpressions(
        ExecutionNode node,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        return node switch
        {
            ExecutionGetOrAddSingleKeyAggregateGroup getOrAdd => getOrAdd with
            {
                Key = Replace(getOrAdd.Key, variablesBySignature),
            },
            ExecutionGetOrAddValueTupleAggregateGroup getOrAdd => getOrAdd with
            {
                Keys = getOrAdd.Keys.Select(key => Replace(key, variablesBySignature)).ToArray(),
            },
            ExecutionAggregateSet aggregateSet => aggregateSet with
            {
                Arguments = aggregateSet
                    .Arguments.Select(argument => Replace(argument, variablesBySignature))
                    .ToArray(),
                FilterPredicate =
                    aggregateSet.FilterPredicate == null
                        ? null
                        : Replace(aggregateSet.FilterPredicate, variablesBySignature),
                AccumulatorInput =
                    aggregateSet.AccumulatorInput == null
                        ? null
                        : Replace(aggregateSet.AccumulatorInput, variablesBySignature),
            },
            ExecutionAggregateCapturedValueSet capturedValueSet => capturedValueSet with
            {
                Value = Replace(capturedValueSet.Value, variablesBySignature),
            },
            ExecutionLet let => let with { Value = Replace(let.Value, variablesBySignature) },
            ExecutionIf branch => branch with
            {
                Condition = Replace(branch.Condition, variablesBySignature),
                Body = ReplaceAggregateBlockExpressions(branch.Body, variablesBySignature),
            },
            ExecutionAppendRow appendRow => appendRow with
            {
                Values = appendRow
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
                Contexts = appendRow.Contexts.Select(context => Replace(context, variablesBySignature)).ToArray(),
                ContextLayout = Replace(appendRow.ContextLayout, variablesBySignature),
            },
            ExecutionCreateGeneratedRow createRow => createRow with
            {
                Values = createRow
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
                Contexts = createRow.Contexts.Select(context => Replace(context, variablesBySignature)).ToArray(),
                ContextLayout = Replace(createRow.ContextLayout, variablesBySignature),
            },
            ExecutionAppendRecord appendRecord => appendRecord with
            {
                Values = appendRecord
                    .Values.Select(value => value with { Value = Replace(value.Value, variablesBySignature) })
                    .ToArray(),
            },
            _ => node,
        };
    }

    private static ExecutionContextLayout? Replace(
        ExecutionContextLayout? contextLayout,
        IReadOnlyDictionary<string, ExecutionVariable> variablesBySignature
    )
    {
        if (contextLayout == null)
            return null;

        return contextLayout with
        {
            Segments = contextLayout
                .Segments.Select(segment => segment with { Value = Replace(segment.Value, variablesBySignature) })
                .ToArray(),
        };
    }
}
