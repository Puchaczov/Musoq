using System.Buffers;
using System.Text.Json;
using Musoq.Benchmarks;

internal static class ConsumerMeasurements
{
    internal static void Run(ProbeOptions options, int size)
    {
        using var probe = ConsumptionProbe.Create(options.Scenario, size);
        if (options.Mode == "direct")
        {
            foreach (var limit in options.Limits)
                ProbeTiming.Measure(
                    options,
                    size,
                    limit,
                    () =>
                    {
                        var (count, hash) = probe.ReadTyped(limit);
                        return new(count, hash);
                    }
                );
            return;
        }

        var path = Enum.Parse<ConsumptionPath>(options.Mode, ignoreCase: true);
        if (options.Consumer == "json")
        {
            var output = new ArrayBufferWriter<byte>();
            foreach (var limit in options.Limits)
                ProbeTiming.Measure(options, size, limit, () => Encode(probe, path, limit, output));
            return;
        }

        foreach (var limit in options.Limits)
            ProbeTiming.Measure(
                options,
                size,
                limit,
                () =>
                {
                    var sink = new HashConsumer(limit);
                    probe.Consume(path, ref sink, CancellationToken.None);
                    return new(sink.Count, sink.Value);
                }
            );
    }

    private static Observation Encode(
        ConsumptionProbe probe,
        ConsumptionPath path,
        int limit,
        ArrayBufferWriter<byte> output
    )
    {
        output.ResetWrittenCount();
        using var writer = new Utf8JsonWriter(output);
        writer.WriteStartArray();
        var sink = new JsonConsumer(writer, limit);
        probe.Consume(path, ref sink, CancellationToken.None);
        writer.WriteEndArray();
        writer.Flush();
        return new(sink.Count, output.WrittenCount);
    }
}
