using System.Collections.Generic;

namespace Musoq.Evaluator.IR.Execution;

/// <summary>The output port shared by every producer writing to the final result.</summary>
public sealed record ExecutionEmitRow(ExecutionVariable Target, GeneratedRowShape Shape)
{
    public bool Accepts(string destination) => string.Equals(Target.Name, destination, StringComparison.Ordinal);
}

/// <summary>Completes the result after the producer body or transfers its ordered buffer.</summary>
public sealed record ExecutionCompleteResult(ExecutionColumnMetadata Columns, string? OwnedBuffer);

/// <summary>
/// Target-independent terminal instructions. Intermediate buffers belong to their operators.
/// A row write to EmitRow.Target publishes a value. Other writes populate internal storage.
/// </summary>
public sealed class ExecutionResultStream
{
    internal ExecutionResultStream(ExecutionBlock block, FinalShapeResult result, bool bufferRows, string? ownedBuffer)
    {
        EmitRow = new ExecutionEmitRow(result.Source with { Name = result.TableName }, result.Shape);
        CompleteResult = new ExecutionCompleteResult(result.ColumnMetadata, ownedBuffer);
        RequiresBuffer = bufferRows;
        Body = LowerBody(block);
    }

    public ExecutionEmitRow EmitRow { get; }
    public ExecutionBlock Body { get; }
    public ExecutionCompleteResult CompleteResult { get; }
    public bool RequiresBuffer { get; }

    private ExecutionBlock LowerBody(ExecutionBlock block)
    {
        var nodes = new List<ExecutionNode>(block.Nodes.Count);
        foreach (var node in block.Nodes)
        {
            switch (node)
            {
                case ExecutionCreateTable create when EmitRow.Accepts(create.Table.Name):
                    if (RequiresBuffer && create.CapacityHint != null)
                        nodes.Add(new ExecutionEnsureTableCapacity(create.Table, create.CapacityHint));
                    break;
                case ExecutionEnsureTableCapacity ensure when EmitRow.Accepts(ensure.Table.Name) && !RequiresBuffer:
                case ExecutionReturnTable returned when EmitRow.Accepts(returned.Table.Name):
                    break;
                default:
                    nodes.Add(node);
                    break;
            }
        }
        return new ExecutionBlock(nodes);
    }
}
