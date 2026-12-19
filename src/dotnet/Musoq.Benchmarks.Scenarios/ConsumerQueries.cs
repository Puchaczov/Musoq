namespace Musoq.Benchmarks.Scenarios;

// Used only by the local streaming probe. These queries are outside the campaign catalog.
internal static class ConsumerQueries
{
    internal const string Population = "select r.Name, r.Amount as Population from bench.rows() r where r.Amount > 0";
    internal const string Wide =
        "select r.Id as Id, r.Name as Name, r.Optional as Optional, r.Amount as Amount, r.Key as Key, r.Text as Text from bench.rows() r";
}
