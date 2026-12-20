using System.Diagnostics.Tracing;

namespace Musoq.Runtime.Diagnostics;

/// <summary>Version 1 of the opt-in Musoq-Execution EventPipe contract.</summary>
[EventSource(Name = "Musoq-Execution")]
internal sealed class QueryEvents : EventSource
{
    internal static readonly QueryEvents Log = new();

    private QueryEvents() { }

    [Event(
        1,
        Version = 1,
        Task = (EventTask)1,
        Opcode = EventOpcode.Start,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void CompileStart(Guid compilationId, string kind) => WriteEvent(1, compilationId, kind);

    [Event(
        2,
        Version = 1,
        Task = (EventTask)1,
        Opcode = EventOpcode.Stop,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void CompileStop(Guid compilationId, string outcome, string cache) =>
        WriteEvent(2, compilationId, outcome, cache);

    [Event(
        3,
        Version = 1,
        Task = (EventTask)2,
        Opcode = EventOpcode.Start,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void ExecuteStart(Guid executionId, Guid compilationId, string kind) =>
        WriteEvent(3, executionId, compilationId, kind);

    [Event(
        4,
        Version = 1,
        Task = (EventTask)2,
        Opcode = EventOpcode.Stop,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void ExecuteStop(Guid executionId, string outcome, long rows) => WriteEvent(4, executionId, outcome, rows);

    [Event(
        5,
        Version = 1,
        Task = (EventTask)3,
        Opcode = EventOpcode.Start,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void PhaseStart(Guid phaseId, Guid compilationId, string phase) =>
        WriteEvent(5, phaseId, compilationId, phase);

    [Event(
        6,
        Version = 1,
        Task = (EventTask)3,
        Opcode = EventOpcode.Stop,
        ActivityOptions = EventActivityOptions.Disable
    )]
    public void PhaseStop(Guid phaseId, Guid compilationId, string phase) =>
        WriteEvent(6, phaseId, compilationId, phase);

    [Event(7, Version = 1)]
    public void FirstRow(Guid executionId) => WriteEvent(7, executionId);

    [Event(8, Version = 1)]
    public void OperatorSummary(
        Guid executionId,
        string operatorId,
        string kind,
        long inputRows,
        long outputRows,
        long buildRows,
        long probeRows
    ) => WriteEvent(8, executionId, operatorId, kind, inputRows, outputRows, buildRows, probeRows);

    [Event(9, Version = 1)]
    public void SourceSummary(
        Guid executionId,
        int sourceIndex,
        long rowsRead,
        long rowsProduced,
        long fieldsDecoded
    ) => WriteEvent(9, executionId, sourceIndex, rowsRead, rowsProduced, fieldsDecoded);

    // EventPipe reads the thread's current activity. Never leave it set while running user code or awaiting.
    internal readonly ref struct Activity
    {
        private readonly Guid _previous;

        internal Activity(Guid id) => SetCurrentThreadActivityId(id, out _previous);

        public void Dispose() => SetCurrentThreadActivityId(_previous);
    }
}
