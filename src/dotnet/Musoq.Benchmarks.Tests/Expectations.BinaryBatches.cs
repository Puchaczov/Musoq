namespace Musoq.Benchmarks.Tests;

public static partial class Expectations
{
    private static void AddBinaryBatches(Dictionary<string, ExpectedResult> results)
    {
        static ExpectedResult Aggregate(long count, long sum) =>
            new(
                [("SamplesRead", typeof(long)), ("Total", typeof(long?))],
                [
                    [count, sum],
                ]
            );

        results.Add("B29_BinaryBatchAggregate", Aggregate(10, -1050));
        results.Add("B29_BinaryBatchLength", Aggregate(10, 174));
        results.Add("B29_BinaryNestedBatch", Aggregate(10, -1050));
        results.Add("B29_BinaryTolerantBatch", Aggregate(9, -922));

        static object[] Observation(int frame, short channel, int magnitude, byte flags, int start, byte length) =>
            [frame, channel, magnitude, flags, length, Enumerable.Range(start, length).Select(n => (byte)n).ToArray()];

        results.Add(
            "B29_BinaryBatchFull",
            new(
                [
                    ("Id", typeof(int)),
                    ("Channel", typeof(short)),
                    ("Magnitude", typeof(int)),
                    ("Flags", typeof(byte)),
                    ("Size", typeof(byte)),
                    ("Info", typeof(byte[])),
                ],
                [
                    Observation(0, -3, -128, 32, 0, 0),
                    Observation(1, -3, -117, 35, 11, 15),
                    Observation(1, -2, -116, 36, 12, 28),
                    Observation(2, -3, -106, 38, 22, 30),
                    Observation(2, -2, -105, 39, 23, 11),
                    Observation(2, -1, -104, 32, 24, 24),
                    Observation(3, -3, -95, 33, 33, 13),
                    Observation(3, -2, -94, 34, 34, 26),
                    Observation(3, -1, -93, 35, 35, 7),
                    Observation(3, 0, -92, 36, 36, 20),
                ]
            )
        );
    }
}
