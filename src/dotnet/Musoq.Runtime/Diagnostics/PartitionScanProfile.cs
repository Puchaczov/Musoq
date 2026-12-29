namespace Musoq.Runtime.Diagnostics;

/// <summary>One synchronous source call. Count accepted rows only, including any ordered replay.</summary>
internal sealed class PartitionScanProfile(SourceProfileRecorder recorder)
{
    private readonly long _start = recorder.Clock.GetTimestamp();
    private readonly OperatorProfileExclusionTarget _exclusion = recorder.CaptureCurrentOperatorExclusionTarget();
    private long _rows;
    private long _first;

    internal void Add(long count)
    {
        if (_rows == 0 && count > 0)
            _first = recorder.Clock.GetTimestamp();
        _rows += count;
    }

    internal void Finish(Exception? error = null)
    {
        var end = recorder.Clock.GetTimestamp();
        var elapsed = recorder.Clock.GetElapsedTime(_start, end);
        recorder.RecordEnumeration(
            new SourceEnumerationProfileBatch(
                true,
                _start,
                _rows,
                _rows > 0,
                _first,
                end,
                elapsed,
                TimeSpan.Zero,
                error is null ? 0 : 1,
                error?.GetType().FullName,
                error?.Message,
                false,
                1,
                0
            )
        );
        _exclusion.ExcludeElapsedTicks(elapsed.Ticks);
    }
}
