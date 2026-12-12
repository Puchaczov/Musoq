namespace Musoq.Evaluator.IR.Execution;

internal abstract partial class ExecutionIrRewriter
{
    protected virtual ExecutionNode RewriteCreateRangeIndex(ExecutionCreateRangeIndex node)
    {
        var second = RewriteOptionalExpression(node.SecondaryKey);
        var candidates = RewriteExpression(node.Candidates);
        var partitionKeys = node.PartitionKeys == null ? null : RewriteAsOfEqualityKeys(node.PartitionKeys);
        var candidateKey = RewriteExpression(node.CandidateKey);
        return
            ReferenceEquals(second, node.SecondaryKey)
            && ReferenceEquals(candidates, node.Candidates)
            && ReferenceEquals(partitionKeys, node.PartitionKeys)
            && ReferenceEquals(candidateKey, node.CandidateKey)
            ? node
            : node with
            {
                Candidates = candidates,
                PartitionKeys = partitionKeys,
                SecondaryKey = second,
                CandidateKey = candidateKey,
            };
    }

    protected virtual ExecutionNode RewriteRangeProbe(ExecutionRangeProbe node)
    {
        var second = RewriteOptionalExpression(node.SecondaryKey);
        var partitionKeys = node.PartitionKeys == null ? null : RewriteAsOfEqualityKeys(node.PartitionKeys);
        var probeKey = RewriteExpression(node.ProbeKey);
        var body = RewriteBlock(node.Body);
        var noMatchBody = RewriteOptionalBlock(node.NoMatchBody);
        return
            ReferenceEquals(second, node.SecondaryKey)
            && ReferenceEquals(partitionKeys, node.PartitionKeys)
            && ReferenceEquals(probeKey, node.ProbeKey)
            && ReferenceEquals(body, node.Body)
            && ReferenceEquals(noMatchBody, node.NoMatchBody)
            ? node
            : node with
            {
                PartitionKeys = partitionKeys,
                SecondaryKey = second,
                ProbeKey = probeKey,
                Body = body,
                NoMatchBody = noMatchBody,
            };
    }
}
