using System.Collections.Frozen;

namespace Musoq.Evaluator.IR.CodeGeneration;

internal enum FinalOutputRowRepresentation
{
    SelectShape,
    SelectValueShape,
    GeneratedRow,
    OwnedBufferRow,
}

/// <summary>Independent final-output decisions shared by method emission, class emission and plan printing.</summary>
internal sealed record FinalOutputPlan(
    StreamResultInfo Result,
    bool IsSupported,
    FinalOutputRowRepresentation RowRepresentation,
    bool BufferFinalRows,
    bool ReuseStoredRows,
    FrozenDictionary<string, string> SourceBuffers,
    FrozenDictionary<string, string> SortedRowBufferSources
)
{
    public bool UsesResultBuffer => BufferFinalRows && OwnedBuffer == null;
    public bool EmitsNoRows { get; init; }
    internal bool EmitsTypedRowsDirectly { get; init; }
    public Execution.ExecutionResultStream? Stream { get; init; }

    public OwnedTerminalBuffer? OwnedBuffer { get; init; }
    public bool UsesGeneratedRow => RowRepresentation == FinalOutputRowRepresentation.GeneratedRow;
    public bool RequiresRowConversion => !UsesGeneratedRow && !ReturnsOwnedRows;
    public bool ReturnsOwnedRows => RowRepresentation == FinalOutputRowRepresentation.OwnedBufferRow;
    public string RowTypeName =>
        OwnedBuffer?.CarrierTypeName ?? (UsesGeneratedRow ? Result.RowTypeName : Result.ShapeTypeName);
    public string ResultRowTypeName => ReturnsOwnedRows ? RowTypeName : Result.RowTypeName;
}

internal sealed record OwnedTerminalBuffer(
    string SourceName,
    string CarrierTypeName,
    string? SequenceField,
    bool SupportsResultRows
);
