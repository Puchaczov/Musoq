using System.Buffers.Binary;
using System.Diagnostics;
using System.Text.Json;
using Musoq.Benchmarks.Scenarios;

namespace CoreProbe;

internal static class BinaryProbe
{
    internal static void Run(string name, int count, int degree)
    {
        if (name == "All")
        {
            foreach (
                var scenario in ExecutionPlanScenarios.All.Where(s =>
                    s.Id.StartsWith("EP_Binary_Main_", StringComparison.Ordinal)
                )
            )
                Run(scenario.Id.Split('_')[^1], count, degree);
            return;
        }
        var scenarioId = "EP_Binary_Main_" + name;
        var definition = ScenarioCatalog.Get(scenarioId);
        var buffers = BinaryEventScenarios.Buffers(definition.DataProfileId, count);
        var expected = Read(buffers, name);
        var fixture = FixtureCatalog.Prepare(definition, count);
        using var query = InstanceCreator.CompileForExecution(
            definition.Sql,
            scenarioId,
            fixture.CreateSchemaProvider(),
            Program.Logger,
            new CompilationOptions(maxDegreeOfParallelismOverride: degree)
        );
        (long, long) Execute()
        {
            var row = query.Run().Single();
            return (row.GetValue<long>(0), row.GetValue<long?>(1)!.Value);
        }
        var raw = Measure(() => Read(buffers, name), expected);
        var engine = Measure(Execute, expected);
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    count,
                    degree,
                    bytes = buffers.Sum(b => b.Length),
                    records = expected.Count,
                    total = expected.Sum,
                    raw,
                    engine,
                }
            )
        );
    }

    private static double[] Measure(Func<(long, long)> operation, (long, long) expected)
    {
        var times = new double[11];
        for (int i = -6; i < times.Length; i++)
        {
            var start = Stopwatch.GetTimestamp();
            var value = operation();
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (value != expected)
                throw new InvalidDataException($"Expected {expected}, observed {value}");
            if (i >= 0)
                times[i] = elapsed;
        }
        return times;
    }

    private enum Field
    {
        Header,
        Bits,
        Conditional,
        Nested,
        Variable,
        Selective,
        Malformed,
    }

    private static (long Count, long Sum) Read(byte[][] buffers, string name)
    {
        var field = Enum.Parse<Field>(name);
        long count = 0,
            total = 0;
        foreach (ReadOnlySpan<byte> buffer in buffers)
        {
            var data = buffer;
            long rows = 0,
                sum = 0;
            while (data.Length >= 8)
            {
                var length = data[7];
                if (data.Length < 8 + length)
                    break;
                int value = field switch
                {
                    Field.Bits => data[0] & 7,
                    Field.Conditional when data[0] != 35 => 0,
                    Field.Variable => length,
                    Field.Selective => BinaryPrimitives.ReadInt16BigEndian(data[1..]),
                    _ => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(3, 4)),
                };
                sum = checked(sum + value);
                rows++;
                data = data[(8 + length)..];
            }
            if (!data.IsEmpty)
            {
                if (field != Field.Malformed)
                    throw new InvalidDataException("Short sensor frame");
                continue;
            }
            count += rows;
            total = checked(total + sum);
        }
        return (count, total);
    }
}
