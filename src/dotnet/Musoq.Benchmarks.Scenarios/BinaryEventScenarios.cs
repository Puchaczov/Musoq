using System.Buffers.Binary;

namespace Musoq.Benchmarks.Scenarios;

internal static class BinaryEventScenarios
{
    private const string Source = " from perf.rows() r";
    private const string Read = Source + " cross apply Interpret<Frame>(r.Payload) f";
    private const string Expand = Read + " cross apply f.Samples x";
    private const string Definition =
        "binary Sensor { Flags: byte, Channel: short be, Magnitude: int le, Size: byte, Info: byte[Size] }; binary Frame { Samples: Sensor repeat until eof }; ";

    internal static IEnumerable<Scenario> Canonical()
    {
        foreach (var scenario in Local())
        {
            var id = scenario.Id switch
            {
                "EP_Binary_Main_Header" => "B29_BinaryBatchAggregate",
                "EP_Binary_Main_Variable" => "B29_BinaryBatchLength",
                "EP_Binary_Main_Nested" => "B29_BinaryNestedBatch",
                "EP_Binary_Main_Malformed" => "B29_BinaryTolerantBatch",
                "EP_Binary_Full" => "B29_BinaryBatchFull",
                _ => null,
            };
            if (id is not null)
                yield return scenario with
                {
                    Id = id,
                };
        }
    }

    internal static IEnumerable<Scenario> Local()
    {
        foreach (var name in new[] { "Header", "Bits", "Variable", "Conditional", "Nested", "Malformed", "Selective" })
        {
            var definition = name switch
            {
                "Bits" => Definition.Replace("Flags: byte", "ModeCode: bits[3], Quality: bits[5]"),
                "Nested" => "binary Reading { Delta: int le }; "
                    + Definition.Replace("Magnitude: int le", "Magnitude: substream[4] as Reading exact"),
                _ => Definition,
            };
            var term = name switch
            {
                "Bits" => "x.ModeCode",
                "Variable" => "Length(x.Info)",
                "Conditional" => "case when x.Flags = 35 then x.Magnitude else 0 end",
                "Nested" => "x.Magnitude.Delta",
                "Selective" => "x.Channel",
                _ => "x.Magnitude",
            };
            var from = name == "Malformed" ? Expand.Replace("Interpret<", "TryInterpret<") : Expand;
            var sql = definition + $"select Count(*) as SamplesRead, Sum(ToInt64({term})) as Total" + from;
            yield return Create("Main_" + name, sql, name == "Malformed" ? "damaged" : "sensors");
            if (name == "Header")
                yield return Create("Dense_Header", sql, "dense");
        }
        yield return Create("Scan", "select r.Id as Id, Length(r.Payload) as Size" + Source);
        yield return Create("Validate", Definition + "select Count(*) as Frames" + Read);
        yield return Create(
            "Field",
            Definition + "select r.Id as Id, x.Channel as Channel, x.Magnitude as Magnitude" + Expand
        );
        yield return Create(
            "Full",
            Definition
                + "select r.Id as Id, x.Channel as Channel, x.Magnitude as Magnitude, x.Flags as Flags, x.Size as Size, x.Info as Info"
                + Expand
        );
        yield return Create(
            "Ordinal",
            Definition + "select r.Id as Id, x.Channel as Channel, x.Ordinal as Seq" + Expand + " with ordinality"
        );
        yield return Create(
            "Group",
            Definition
                + "select x.Channel as Channel, Count(*) as Hits"
                + Expand
                + " where x.Magnitude >= 0 group by x.Channel"
        );
        foreach (var (name, fields, term) in Features())
        {
            var schema =
                fields.StartsWith("binary ", StringComparison.Ordinal)
                || fields.StartsWith("text ", StringComparison.Ordinal)
                    ? fields
                    : $"binary Frame {{ {fields} }}; ";
            var from = name switch
            {
                "Partial" => Read.Replace("Interpret<", "PartialInterpret<"),
                "Offset" => Source + " cross apply InterpretAt<Frame>(r.Payload, 1) f",
                _ => Read,
            };
            yield return Create(
                "Feature_" + name,
                schema + "select r.Id as Id, " + term + " as Observed" + from,
                "feature"
            );
        }
    }

    private static IEnumerable<(string, string, string)> Features()
    {
        yield return (
            "Primitives",
            "N: byte, A: short be, B: int le, V: float le, W: double be",
            "f.A + f.B + f.V + f.W"
        );
        yield return ("Unaligned", "K: bits[3], Code: bits[11], _: align[8]", "f.Code");
        yield return ("Counted", "N: byte, Data: short be[N]", "f.Data[0]");
        yield return ("Fixed", "N: byte, Data: byte[2]", "f.Data[1]");
        yield return ("Sentinel", "N: byte, Data: byte repeat until Data = 9", "Length(f.Data)");
        yield return (
            "Lax",
            "binary Head { Code: byte }; binary Frame { H: substream[3] as Head lax, AfterHead: byte }; ",
            "f.AfterHead"
        );
        yield return (
            "Parent",
            "binary Child { Data: byte[parent.N] }; binary Frame { N: byte, C: Child }; ",
            "Length(f.C.Data)"
        );
        yield return (
            "Generic",
            "binary Scalar { V: byte }; binary Pair<T> { Items: T[2] }; binary Frame { P: Pair<Scalar> }; ",
            "f.P.Items[1].V"
        );
        yield return (
            "Inheritance",
            "binary BaseData { N: byte }; binary Frame extends BaseData { Extra: byte }; ",
            "f.Extra"
        );
        yield return (
            "Optional",
            "N: byte const 2, Extra: byte when N = 2, Code: byte, Combined: N + Code",
            "f.Combined"
        );
        yield return ("Switch", "N: byte, Value: switch N { 2 => Normal: byte, _ => Other: byte }", "f.Value.Case");
        yield return ("String", "_: byte[19], Tag: string[3] ascii", "f.Tag");
        yield return (
            "Embedded",
            "text TagText { Code: chars[3] }; binary Frame { _: byte[19], Tag: string[3] ascii as TagText }; ",
            "f.Tag.Code"
        );
        yield return ("Offset", "Code: short be", "f.Code");
        yield return ("Partial", "N: byte, Data: byte[24]", "f.BytesConsumed");
    }

    private static Scenario Create(string name, string sql, string profile = "sensors") =>
        new(
            "EP_Binary_" + name,
            "Interpretation",
            "Read industrial sensor batches, " + name,
            sql,
            "binary-text/4,7",
            Ordered: false,
            ValidatePrimitiveTypes: name != "Full",
            FixtureId: "binary-events",
            DataProfileId: profile
        );

    internal static string Describe(Scenario scenario) =>
        scenario.DataProfileId switch
        {
            "dense" => "N records in buffers of up to 1000 observations, including the final short buffer.",
            "feature" => "N independent 22-byte calibration headers, varying signed and floating point values.",
            "damaged" => "N frames of 1..7 observations. Every seventeenth frame ends in a truncated observation.",
            _ => "N frames of 1..7 observations, mixed endian, 0..31 bytes per payload.",
        };

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var buffers = Buffers(scenario.DataProfileId, count);
        var rows = buffers
            .Select((buffer, id) => new PerformanceRow(id, "", 0, null, 0, "", 0, "", [], buffer))
            .ToArray();
        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new PerformanceProvider(rows, [], scenario.DataProfileId)
        );
    }

    internal static byte[][] Buffers(string profile, int count)
    {
        if (profile == "dense")
            return Enumerable
                .Range(0, (count + 999) / 1000)
                .Select(i => Frame(i, Math.Min(1000, count - i * 1000), false))
                .ToArray();
        return Enumerable
            .Range(0, count)
            .Select(i =>
                profile == "feature" ? Calibration(i) : Frame(i, 1 + i % 7, profile == "damaged" && i % 17 == 0)
            )
            .ToArray();
    }

    private static byte[] Frame(int id, int count, bool damaged)
    {
        var data = new byte[count * 39 + 1];
        var pos = 0;
        for (var j = 0; j < count; j++)
        {
            int k = id * 11 + j;
            var size = (k * 13) & 31;
            data[pos++] = (byte)(32 + (k & 7));
            BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(pos), (short)(j - 3));
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(pos + 2), k % 257 - 128);
            data[pos + 6] = (byte)size;
            pos += 7;
            for (var i = 0; i < size; i++)
                data[pos++] = unchecked((byte)(k + i));
        }
        if (damaged)
            data[pos++] = 0xFF;
        return damaged && id % 3 != 0 ? data[..(pos - (id % 3 == 1 ? 3 : 6))] : data[..pos];
    }

    private static byte[] Calibration(int i)
    {
        var bytes = new byte[22];
        bytes[0] = 2;
        bytes[1] = (byte)(i % 8);
        bytes[2] = 9;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(3), i & 127);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(7), i % 4 + 0.5f);
        BinaryPrimitives.WriteDoubleBigEndian(bytes.AsSpan(11), -0.25);
        "rpm"u8.CopyTo(bytes.AsSpan(19));
        return bytes;
    }
}
