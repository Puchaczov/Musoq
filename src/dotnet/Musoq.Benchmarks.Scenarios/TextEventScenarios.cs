using System.Globalization;

namespace Musoq.Benchmarks.Scenarios;

internal static class TextEventScenarios
{
    private const string Source = "from perf.rows() r";
    private const string Tail = ", Body: rest";
    private const string Prefix = "Channel: until '::', ";
    private const string Primary = "EP_Text_Main_";

    internal static IEnumerable<Scenario> Canonical()
    {
        foreach (var (name, fields, predicate) in Definitions())
        {
            if (name is not ("Fixed" or "Regex" or "Optional"))
                continue;
            var id = name switch
            {
                "Fixed" => "B30_TextFixed",
                "Regex" => "B31_TextPattern",
                _ => "B32_TextOptional",
            };
            var schema = name == "Optional" ? fields + " escaped" : fields;
            yield return Create(
                id,
                $"Count {name} alerts from variable length telemetry including truncated input.",
                CountSql(schema, predicate)
            );
        }
        yield return Create(
            "B32_TextPartial",
            "Inspect partial telemetry decoding and the last consumed character.",
            PartialSql
        );

        // Keep the SQL and input distributions identical to the focused Local controls.
        foreach (var scenario in Local())
        {
            var id = scenario.Id switch
            {
                "EP_Text_Feature_Nested" => "B32_TextNested",
                "EP_Text_Feature_RepeatChild" => "B32_TextRepeatChild",
                "EP_Text_Feature_Inheritance" => "B32_TextInheritance",
                "EP_Text_Feature_Chained" => "B32_TextChained",
                "EP_Text_Full_Escaped" => "B32_TextEscaped",
                _ => null,
            };
            if (id is not null)
                yield return scenario with
                {
                    Id = id,
                };
        }
    }

    private static string CountSql(string fields, string predicate) =>
        $"text Alert {{ {fields}{Tail} }}; select Count(*) as Hits {Source} cross apply TryParse<Alert>(r.Text) p where {predicate}";

    internal static IEnumerable<Scenario> Local()
    {
        yield return Create(
            "EP_Text_Scan",
            "Read the raw event column.",
            "select r.Text as Message, r.Id as Id " + Source
        );
        foreach (var (name, fields, predicate) in Definitions())
        {
            var schema = $"text Alert {{ {fields}{Tail} }}; ";
            var apply = Source + " cross apply TryParse<Alert>(r.Text) p";
            yield return Create(Primary + name, $"Count matching {name} events.", CountSql(fields, predicate));
            yield return Create(
                "EP_Text_Validate_" + name,
                $"Validate {name} records.",
                schema + $"select Count(*) as Hits {apply}"
            );
            yield return Create(
                "EP_Text_Field_" + name,
                $"Read the selected {name} field.",
                schema + $"select r.Id as Id, p.Tag as Tag {apply}"
            );
            yield return Create(
                "EP_Text_Full_" + name,
                $"Materialize {name} events.",
                schema
                    + $"select r.Id as Id, "
                    + (fields.StartsWith(Prefix, StringComparison.Ordinal) ? "p.Channel as Channel, " : "")
                    + $"p.Tag as Tag, p.Body as Body {apply}"
            );
        }
        foreach (var (name, schema, predicate) in Additional())
            yield return Create(
                "EP_Text_Feature_" + name,
                $"Inspect {name} telemetry.",
                schema + $" select Count(*) as Hits {Source} cross apply TryParse<Alert>(r.Text) p where {predicate}",
                name
            );
        yield return Create(
            "EP_Text_Feature_Chained",
            "Break a strict event into channel and payload.",
            "text Envelope { Code: until '::', Data: rest }; text DataLine { Detail: rest }; select Count(*) as Hits from perf.rows() r cross apply Parse<Envelope>(r.Text) p outer apply TryParse<DataLine>(p.Data) d where p.Code = 'HEAT' and d.Detail is not null",
            "Chained"
        );
        yield return Create("EP_Text_Feature_Partial", "Locate truncated event tags.", PartialSql);
        foreach (var projection in ProjectionControls())
            yield return projection;
    }

    private static IEnumerable<Scenario> ProjectionControls()
    {
        const string prefix = "text Unit { Code: chars[4] }; ";
        const string fields = "select r.Id as Id, ";
        const string apply = " as Code from perf.rows() r cross apply TryParse<Alert>(r.Text) p";
        yield return Create(
            "EP_Text_Project_Nested",
            "Export one nested field.",
            prefix + "text Alert { Meta: Unit, Body: rest }; " + fields + "p.Meta.Code" + apply
        );
        yield return Create(
            "EP_Text_Project_Inheritance",
            "Export one inherited field.",
            prefix + "text Alert extends Unit { Body: rest }; " + fields + "p.Code" + apply
        );
        yield return Create(
            "EP_Text_Project_Partial",
            "Export a partially parsed field and its failure location.",
            "text Alert { Channel: chars[4], Separator: literal '::', Body: rest }; "
                + fields
                + "p.ParsedFields.Channel as Code, p.ErrorField as Fault from perf.rows() r cross apply PartialParse<Alert>(r.Text) p order by r.Id"
        );
    }

    private static IEnumerable<(string Name, string Fields, string Predicate)> Definitions()
    {
        yield return ("Delimiter", "Tag: until ':'", "p.Tag = 'HEAT'");
        yield return ("Regex", "Tag: pattern '[A-Z]{4}'", "p.Tag = 'HEAT'");
        yield return ("Fixed", "Tag: chars[4]", "p.Tag = 'HEAT'");
        yield return ("Escaped", Prefix + "Tag: between '<' '>' escaped", "p.Tag = 'a>b'");
        yield return ("Optional", Prefix + "Tag: optional between '<' '>'", "p.Tag = 'ok'");
        yield return ("Unicode", "Tag: until '::'", "p.Body like '%京都'");
        yield return ("Malformed", "Tag: until '::'", "p.Tag is not null");
    }

    internal const string PartialSql =
        "text Alert { Channel: chars[4], Separator: literal '::', Body: rest }; select r.Id as Id, p.BytesConsumed as Consumed, p.ErrorField as Fault from perf.rows() r cross apply PartialParse<Alert>(r.Text) p order by r.Id";

    private static IEnumerable<(string Name, string Schema, string Predicate)> Additional()
    {
        yield return ("Token", "text Alert { Tag: token, _: whitespace+, Body: rest trim };", "p.Tag = 'warm'");
        yield return (
            "Capture",
            "text Alert { Data: pattern '(?<Tag>[A-Z]+)::' capture (Tag), Body: rest };",
            "p.Data.Tag = 'HEAT'"
        );
        yield return (
            "Nested",
            "text Unit { Code: chars[4] }; text Alert { Meta: Unit, Body: rest };",
            "p.Meta.Code = 'HEAT'"
        );
        yield return (
            "Inheritance",
            "text Unit { Code: chars[4] }; text Alert extends Unit { Body: rest };",
            "p.Code = 'HEAT'"
        );
        yield return ("Balanced", "text Alert { Code: between '(' ')' nested, Body: rest };", "p.Code = 'a(b)c'");
        yield return ("Repeat", "text Alert { Samples: repeat chars[2] until ';', Body: rest };", "p.Body = 'hot'");
        yield return (
            "RepeatChild",
            "text Unit { Value: chars[2] }; text Alert { Samples: repeat Unit until ';', Body: rest };",
            "p.Body = 'hot'"
        );
        yield return ("Unmatched", "text Alert { Code: switch { pattern 'H' => chars[4] } };", "p.Code = 'HEAT'");
        yield return (
            "Switch",
            "text Alert { Code: switch { pattern 'H' => chars[4], pattern 'A' => chars[4], pattern 'C' => chars[4], _ => rest } };",
            "p.Code = 'HEAT'"
        );
    }

    internal static Scenario Create(string id, string description, string sql, string profile = "event") =>
        new(
            id,
            "Interpretation",
            description,
            sql,
            "binary-text/5,7,8",
            Ordered: sql.Contains("order by", StringComparison.Ordinal),
            FixtureId: "text-events",
            DataProfileId: profile
        );

    internal static string Describe(Scenario scenario) =>
        $"Zero-based event sequence, 4096-row chunks, profile {scenario.DataProfileId}. Alternating thermal state, variable payload lengths, 1 in 17 truncated in event profile.";

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var rows = Enumerable
            .Range(0, count)
            .Select(i => new PerformanceRow(i, "", 0, null, 0, "", 0, Message(i, scenario.DataProfileId), [], []))
            .ToArray();
        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new PerformanceProvider(rows, [], scenario.DataProfileId)
        );
    }

    private static string Message(int i, string profile)
    {
        var hot = i % 2 == 0;
        var code = hot ? "HEAT" : "COOL";
        var serial = i.ToString("D6", CultureInfo.InvariantCulture);
        var tail = serial + new string('~', i * 19 % 101) + (i % 3 == 0 ? "Ω🌿京都" : "e\u0301Bergen");
        return profile switch
        {
            "Token" => (hot ? "warm" : "cold") + " \t " + tail,
            "Balanced" => (hot ? "(a(b)c)" : "(x)") + tail,
            "Repeat" or "RepeatChild" => new string('7', 2 * (i % 13)) + ";" + (hot ? "hot" : "cold"),
            "Switch" when i % 4 == 1 => "AMBI" + tail,
            "Switch" when i % 8 == 3 => "IDLE" + tail,
            "event" when i % 17 == 0 => "!",
            "event" => code
                + "::"
                + (
                    (i % 4) switch
                    {
                        0 => @"<a\>b>",
                        1 => "<ok>",
                        2 => @"<a\\b>",
                        _ => "",
                    }
                )
                + tail,
            _ => code + "::" + tail,
        };
    }
}
