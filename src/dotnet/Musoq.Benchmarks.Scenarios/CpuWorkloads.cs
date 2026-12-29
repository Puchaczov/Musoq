using System.Globalization;
using System.Text;

namespace Musoq.Benchmarks.Scenarios;

internal static class CpuWorkloads
{
    private const string Joined =
        "with samples as (select a.Id as Id, b.Partition as P, b.Subkey as N from perf.rows() a inner join perf.right() b on a.Id = b.Id) ";

    internal static IEnumerable<Scenario> Cases()
    {
        yield return Case(
            "Long",
            "param(ids: long[]) select a.Id as Id from perf.rows() a where a.Id::long in $ids"
        ) with
        {
            MembershipIds = Array.AsReadOnly(Enumerable.Range(0, 128).ToArray()),
        };
        yield return Case(
            "Token",
            "text Entry { Word: token, _: whitespace+, Tail: rest }; select p.Word as Word from perf.rows() r cross apply Parse<Entry>(r.Text) p"
        );
        yield return Case(
            "Unicode",
            "binary Entry { Word: string[512] utf16le nullterm }; select p.Word as Word from perf.rows() r cross apply Interpret<Entry>(r.Payload) p"
        );
        foreach (var order in new[] { "Ascending", "Reversed", "Shuffled", "Peers" })
            yield return Case(order, "select r.Id as Id from perf.rows() r order by r.Id", true);
        foreach (var density in new[] { 0, 1, 50, 99, 100 })
            yield return Case(
                "Null" + density.ToString(CultureInfo.InvariantCulture),
                Joined + "select r.Id as Id from samples r where r.N is null or (r.N >= 2 and r.N < 16)"
            );
        yield return Case(
            "Mixed",
            "with samples as (select a.StringKey as Label, b.Partition as P from perf.rows() a inner join perf.right() b on a.Id = b.Id) select r.Label as Label from samples r where r.P >= 2 and r.P < 16"
        );
        yield return Case("Arithmetic", Joined + "select r.P * 2 + r.Id as Score from samples r where r.P >= 1");
        yield return Case(
            "Reuse",
            Joined
                + "select a.Id as Id from samples a where a.P < 1 union all select b.Id as Id from samples b where b.P >= 3"
        );
        yield return Case(
            "Reductions",
            Joined
                + "select Count(r.N) as Present, Min(r.N) filter (where r.P >= 2) as Low, Max(r.N) as High from samples r"
        );
        yield return Case("Sum", Joined + "select Sum(r.P) as Total from samples r");
        yield return Case("Window", "select RowNumber() over (order by r.Id) as Position from perf.rows() r");
        yield return Case("Groups", "select r.Partition as K, Count(*) as C from perf.rows() r group by r.Partition");
        yield return Case(
            "Join",
            "select a.Id as Id, b.Partition as P from perf.rows() a inner join perf.right() b on a.Id = b.Id"
        );
    }

    private static Scenario Case(string profile, string sql, bool ordered = false) =>
        new(
            "V_Cpu" + profile,
            "CPU",
            $"Profile {profile}. Ids 0..N-1, partition=Id%64, shuffled right input. Null profiles omit the first configured percentage of each 100 IDs. Peers use four repeated keys.",
            sql,
            "core/7",
            ordered,
            FixtureId: "cpu",
            DataProfileId: profile
        );

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var profile = scenario.DataProfileId;
        var density = profile.StartsWith("Null", StringComparison.Ordinal)
            ? int.Parse(profile.AsSpan(4), CultureInfo.InvariantCulture)
            : 0;
        var rows = new PerformanceRow[count];
        var text = profile == "Token" ? new string('x', 512) + "  end" : "";
        var bytes = profile == "Unicode" ? Encoding.Unicode.GetBytes(new string('x', 255) + "\0") : [];
        for (var i = 0; i < count; i++)
        {
            var id = profile == "Peers" ? i % 4 : i;
            rows[i] = new(
                id,
                id.ToString("D8", CultureInfo.InvariantCulture),
                id % 64,
                i % 100 < density ? null : id % 64,
                0m,
                "",
                id % 4,
                text,
                [],
                bytes
            );
        }
        var right = rows.ToArray();
        StandardDataProfiles.Shuffle(right);
        if (profile == "Reversed")
            Array.Reverse(rows);
        if (profile == "Shuffled")
            StandardDataProfiles.Shuffle(rows);
        return new(
            scenario,
            count,
            VectorizationScenarios.Requirements(scenario, count),
            () => new PerformanceProvider(rows, right, "scalar-serial")
        );
    }
}
