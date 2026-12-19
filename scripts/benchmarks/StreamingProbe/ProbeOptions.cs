using System.Globalization;

internal sealed record ProbeOptions(
    string Scenario,
    string Mode,
    string Consumer,
    int[] Sizes,
    int[] Limits,
    int WarmupMs,
    int Samples,
    int Workers
)
{
    internal bool IsValueProbe => Mode is "dynamic" or "direct" or "forwarded" or "allocated" or "fused";

    internal static ProbeOptions Parse(string[] args)
    {
        if (args.Length % 2 != 0)
            throw new ArgumentException("Supply an argument after each option.");
        var options = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i += 2)
            options.Add(args[i], args[i + 1]);

        var parsed = new ProbeOptions(
            Value("--case", "BQ_Project"),
            Value("--mode", "stream"),
            Value("--consumer", "hash"),
            PositiveNumbers(Value("--sizes", "100000")),
            Value("--limits", "1,10,100,128,129,all")
                .Split(',')
                .Select(x => x == "all" ? int.MaxValue : Positive(x))
                .ToArray(),
            Positive(Value("--warmup-ms", "1500")),
            Positive(Value("--samples", "55")),
            Positive(Value("--workers", Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture)))
        );
        if (options.Count != 0)
            throw new ArgumentException($"Unknown option {options.Keys.First()}.");
        if (parsed.IsValueProbe)
        {
            if (parsed.Consumer != "hash" && (parsed.Consumer != "json" || parsed.Mode == "direct"))
                throw new ArgumentException("Choose hash for direct or hash or json for a consumer.");
            if (args.Contains("--workers"))
                throw new ArgumentException("Worker overrides apply only to query probes.");
            return parsed;
        }
        if (parsed.Mode is not ("stream" or "typed" or "collected" or "raw" or "reader"))
            throw new ArgumentException("Expected stream, typed, collected, raw or reader.");
        if (parsed.Consumer is not ("hash" or "sum" or "count"))
            throw new ArgumentException("Expected hash, sum or count.");
        return parsed;

        string Value(string key, string fallback)
        {
            var value = options.GetValueOrDefault(key, fallback);
            options.Remove(key);
            return value;
        }
    }

    private static int[] PositiveNumbers(string text) => text.Split(',').Select(Positive).ToArray();

    private static int Positive(string text)
    {
        var number = int.Parse(text, CultureInfo.InvariantCulture);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        return number;
    }
}
