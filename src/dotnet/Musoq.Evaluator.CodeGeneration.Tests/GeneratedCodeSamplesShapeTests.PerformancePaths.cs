using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks;

namespace Musoq.Evaluator.Tests;

public sealed partial class GeneratedCodeSamplesShapeTests
{
    private static readonly string[] BenchmarkShapeFiles =
    [
        "B01_Scan_BenchmarkStream.cs",
        "B01_Scan_BenchmarkTyped.cs",
        "B01_Wide_BenchmarkStream.cs",
        "B08_LeftJoin_BenchmarkStream.cs",
        "B13_Apply_BenchmarkStream.cs",
        "B16_RowsFrame_BenchmarkStream.cs",
        "B16_RowsFrame_BenchmarkTyped.cs",
        "B20_TopOffset_BenchmarkStream.cs",
        "B22_Recursive_BenchmarkStream.cs",
        "B30_TextDelimited_BenchmarkStream.cs",
        "B31_TextCaptures_BenchmarkStream.cs",
        "B32_Partial_BenchmarkStream.cs",
        "B32_TryParse_BenchmarkStream.cs",
        "X05_CollectionPivot_BenchmarkStream.cs",
        "X08_PacketAnalytics_BenchmarkStream.cs",
        "X09_RecursiveChunks_BenchmarkStream.cs",
    ];

    private static readonly Lazy<GeneratedCodeSampleFile[]> BenchmarkShapeSamples = new(LoadBenchmarkShapeSamples);

    private static GeneratedCodeSampleFile[] LoadBenchmarkShapeSamples()
    {
        var directory = BenchmarkSnapshotGenerator.DirectoryPath;
        var manifest = BenchmarkSnapshotManifest.Parse(
            File.ReadAllText(Path.Combine(directory, BenchmarkSnapshotManifest.FileName))
        );
        var cases = manifest.Cases.ToLookup(item => item.File, StringComparer.Ordinal);
        return BenchmarkShapeFiles
            .Select(file => new GeneratedCodeSampleFile(
                file,
                "OfficialBenchmark",
                File.ReadAllText(Path.Combine(directory, file)),
                cases[file].First().OutputType
            ))
            .ToArray();
    }

    private static GeneratedCodeSampleFile ReadBenchmarkSample(string file) =>
        BenchmarkShapeSamples.Value.Single(sample => sample.FileName == file);

    [TestMethod]
    [DataRow("B08_LeftJoin_BenchmarkStream.cs")]
    [DataRow("B13_Apply_BenchmarkStream.cs")]
    [DataRow("B31_TextCaptures_BenchmarkStream.cs")]
    [DataRow("B32_Partial_BenchmarkStream.cs")]
    public void OrderedSingleConsumer_ForwardsValuesWithoutIntermediateRows(string file)
    {
        var code = ReadBenchmarkSample(file).Content;
        Assert.DoesNotContain("StoreTable [statement0", code);
        Assert.DoesNotContain("new Statement0Row0(", code);
        Assert.DoesNotContain("List<Statement0Row0>", code);
        Assert.Contains("SortRecordsIfUnordered", code);
    }

    [TestMethod]
    public void OrderedPage_CreatesOnlyTheVisibleResultRow()
    {
        var code = ReadBenchmarkSample("B20_TopOffset_BenchmarkStream.cs").Content;
        Assert.Contains("yield return new ResultRow0(resultRecord.Id, resultRecord.Name);", code);
        Assert.DoesNotContain("new ResultShape0(", code);
        Assert.DoesNotContain("foreach (var __musoqShapeRow in", code);
    }

    [TestMethod]
    [DataRow("B13_Apply_BenchmarkStream.cs")]
    [DataRow("X05_CollectionPivot_BenchmarkStream.cs")]
    public void ScalarBenchmarkSamples_UseDirectTypedOrdinalityWithoutWrapperChunks(string file)
    {
        var code = ReadBenchmarkSample(file).Content;
        Assert.Contains("is int[]", code);
        Assert.Contains("is List<int>", code);
        Assert.DoesNotContain("PrimitiveTypeEntity<", code);
        Assert.DoesNotContain("ConvertScalarEnumerableToTypedChunks", code);
        Assert.DoesNotContain("ConvertEnumerableOutputToChunks<int>", code);
    }

    [TestMethod]
    [DataRow("B16_RowsFrame_BenchmarkStream.cs")]
    [DataRow("B16_RowsFrame_BenchmarkTyped.cs")]
    public void WindowBenchmarkSamples_SortAndReturnOwnedBufferWithStableTies(string file)
    {
        var code = ReadBenchmarkSample(file).Content;
        Assert.Contains("SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence] (adaptive)", code);
        Assert.DoesNotContain("result.Sort(", code);
        Assert.Contains("EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create", code);
        Assert.Contains("return left.__musoqSequence.CompareTo(right.__musoqSequence);", code);
        Assert.Contains("return result;", code);
        Assert.DoesNotContain("result.OrderBy", code);
        Assert.DoesNotContain("__musoqFinalShapeRows", code);
    }

    [TestMethod]
    public void WideBenchmarkSample_ReturnsSortCarrierWithoutAnotherFullWidthShape()
    {
        var code = ReadBenchmarkSample("B01_Wide_BenchmarkStream.cs").Content;
        Assert.Contains("TransferOwnedRows [resultOrderRecords -> result: ResultRow0WithSortKeys]", code);
        Assert.Contains(
            "SortIntegerRecords(resultOrderRecords, ResultRow0WithSortKeysComparer.Instance, static row => row.Id, false);",
            code
        );
        Assert.Contains("return resultOrderRecords;", code);
        Assert.Contains("ResultRow0WithSortKeys : Row", code);
        Assert.Contains("return ComputeShapeRows_compiled_0(", code);
        Assert.DoesNotContain("yield return __musoqShapeRow;", code);
        Assert.DoesNotContain("yield return new ResultRow0(", code);
        Assert.DoesNotContain("new ResultShape0", code);
        Assert.DoesNotContain("__musoqFinalShapeRows", code);
    }

    [TestMethod]
    public void TolerantBenchmarkSample_UsesStatementCatchWithoutCapturingDelegate()
    {
        var code = ReadBenchmarkSample("B32_TryParse_BenchmarkStream.cs").Content;
        Assert.Contains("catch (global::Musoq.Schema.Interpreters.ParseException)", code);
        Assert.DoesNotContain("new Func<", code);
        Assert.Contains("Valid? pRows = null;", code);
        Assert.DoesNotContain("new Statement0Row0(", code);
    }

    [TestMethod]
    [DataRow("Statement0Row0", "r_Key,r_Text,p_Body,p_Tail")]
    [DataRow("Statement1Row0", "r_Key,p_Body,t_Level")]
    [DataRow("Statement2Row0", "t_Level,r_Count___,r_Sum_p_Body_Value__Int64_")]
    public void PacketBenchmarkSample_CarriesOnlyLivePassthroughFields(string carrier, string expected)
    {
        var code = ReadBenchmarkSample("X08_PacketAnalytics_BenchmarkStream.cs").Content;
        var declaration = CSharpSyntaxTree
            .ParseText(code)
            .GetRoot()
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Single(type => type.Identifier.ValueText == carrier);
        var fields = declaration
            .Members.OfType<PropertyDeclarationSyntax>()
            .Select(static property => property.Identifier.ValueText)
            .Where(static name =>
                name.StartsWith("r_", StringComparison.Ordinal)
                || name.StartsWith("p_", StringComparison.Ordinal)
                || name.StartsWith("t_", StringComparison.Ordinal)
            )
            .ToArray();
        CollectionAssert.AreEquivalent(expected.Split(','), fields);
        Assert.DoesNotContain("Statement3Row0", code);
        Assert.Contains("HashProbe [", code);
        Assert.Contains("GetOrAddSingleKeyAggregateGroup [", code);
        Assert.Contains("p_Tail", code);
        Assert.Contains("Tail=Length", code);
        Assert.Contains("Repeat [b in rp.p.Tail]", code);
        Assert.Contains("Label=Discard, Number=Discard", code);
        Assert.Contains(".Entry()", code);
        Assert.DoesNotContain("Array.Empty<byte>()", code);
    }
}
