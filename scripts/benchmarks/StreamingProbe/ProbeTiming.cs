using System.Diagnostics;

internal readonly record struct Observation(int Rows, long Checksum);

internal static class ProbeTiming
{
    internal const string Header =
        "case,mode,consumer,size,workers,limit,rows,checksum,medianNs,p90Ns,meanNs,allocatedBytes,gen0,gen1,gen2";

    internal static void Measure(ProbeOptions options, int size, int limit, Func<Observation> action)
    {
        var expected = action();
        var timer = Stopwatch.StartNew();
        var calls = 0;
        do
        {
            Check(action());
            calls++;
        } while (calls < 10 || timer.ElapsedMilliseconds < options.WarmupMs);

        var times = new double[options.Samples];
        var bytes = new long[options.Samples];
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        for (var i = 0; i < times.Length; i++)
        {
            var before = GC.GetTotalAllocatedBytes(true);
            var start = Stopwatch.GetTimestamp();
            var value = action();
            times[i] = Stopwatch.GetElapsedTime(start).TotalNanoseconds;
            bytes[i] = GC.GetTotalAllocatedBytes(true) - before;
            Check(value);
        }

        gen0 = GC.CollectionCount(0) - gen0;
        gen1 = GC.CollectionCount(1) - gen1;
        gen2 = GC.CollectionCount(2) - gen2;
        Array.Sort(times);
        Array.Sort(bytes);
        var middle = times.Length / 2;
        var p90 = times[(int)Math.Ceiling(times.Length * 0.9) - 1];
        Console.WriteLine(
            $"{options.Scenario},{options.Mode},{options.Consumer},{size},{options.Workers},{limit},{expected.Rows},{expected.Checksum},{times[middle]:F0},{p90:F0},{times.Average():F0},{bytes[middle]},{gen0},{gen1},{gen2}"
        );

        void Check(Observation current)
        {
            if (current != expected)
                throw new InvalidOperationException($"Inconsistent result. Expected {expected}, received {current}.");
        }
    }
}
