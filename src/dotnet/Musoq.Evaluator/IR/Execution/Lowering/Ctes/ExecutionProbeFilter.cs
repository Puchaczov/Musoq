using System.Linq;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record ExecutionProbeFilter(ExecutionVariable Rows, ExecutionVariable Hash, string Column)
{
    internal static ExecutionSourceLoop Bind(HashJoinBuildContext context, ExecutionSourceLoop probe)
    {
        if (
            context.Join.ProbeFilter is not { } filter
            || context.Sides.Probe.Node is not PhysicalSchemaScanNode scan
            || scan.SourceContextId != filter.SourceId
            || probe
                is not ExecutionForEach
                {
                    Source: ExecutionRowStream
                    {
                        Kind: ExecutionRowStreamKind.Chunks,
                        HasRecordBatches: false,
                        IsValueEnumerable: false
                    } stream
                } loop
            || !context.Sides.Probe.Setup.OfType<ExecutionSourceScan>().Any(source => source.Rows == stream.Variable)
        )
            return probe;
        return loop with { ProbeFilter = new(stream.Variable, context.Hash, filter.Column) };
    }
}
