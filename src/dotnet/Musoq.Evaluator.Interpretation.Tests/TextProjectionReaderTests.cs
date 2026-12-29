using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class TextProjectionReaderTests
{
    [TestMethod]
    [DataRow("Parse")]
    [DataRow("TryParse")]
    public void FreshTextResultsRemainIndependentAcrossExecutions(string operation)
    {
        var sql =
            $"text Zone {{ Code: chars[2], Contents: rest }}; select p.Code, p.Contents from #schema.first() f cross apply {operation}<Zone>(f.Text) p";
        var first = new TextEntity { Text = "aaone" };
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            first,
            new TextEntity { Text = "bbtwo" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "reusable scalar reader");
        StringAssert.Contains(inspection.GeneratedCSharpCode, ".__MusoqOwnTextRow(");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        first.Text = "xxthree";
        using var again = query.RunTable();
        CollectionAssert.AreEquivalent(
            new[] { "xxthree", "bbtwo" },
            again.Select(r => r.GetValue<string>(0) + r.GetValue<string>(1)).ToArray()
        );
        CollectionAssert.AreEquivalent(
            new[] { "aaone", "bbtwo" },
            rows.Select(r => r.GetValue<string>(0) + r.GetValue<string>(1)).ToArray()
        );
    }

    [TestMethod]
    [DataRow("text Zone { Code: rest };", "PartialParse<Zone>(f.Text)", "p.BytesConsumed")]
    [DataRow(
        "text ParentRow { __MusoqOwnTextRow: chars[1] }; text Zone extends ParentRow { Tail: rest };",
        "TryParse<Zone>(f.Text)",
        "p.Tail"
    )]
    [DataRow("text Zone { __MusoqOwnTextRow: rest };", "TryParse<Zone>(f.Text)", "p.__MusoqOwnTextRow")]
    public void PartialAndConflictingNamesUseTheGeneralReader(string declaration, string call, string field)
    {
        var sql = $"{declaration} select {field} from #schema.first() f cross apply {call} p";
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new TextEntity { Text = "az" },
        ]);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        Assert.DoesNotContain("fresh text result", inspection.PhysicalPlanText);
    }

    [TestMethod]
    public void OptionalDelimitersShortCircuitMissingOpenAndRollBackFailedClose()
    {
        const string sql = """
            text Note { Caption: optional between '«界' '»', Detail: rest };
            select p.Caption, p.Detail from #schema.first() f cross apply Parse<Note>(f.Text) p
            """;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "«界x»tail" },
            new() { Text = "«界truncated" },
            new() { Text = "«" },
            new() { Text = "other" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "!base.LookaheadMatches(data,");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEquivalent(
            new[] { "x-tail", "null-«界truncated", "null-«", "null-other" },
            rows.Select(r => (r.GetValue<string>(0) ?? "null") + "-" + r.GetValue<string>(1)).ToArray()
        );
    }

    [TestMethod]
    public void PartialMetadataResetsAfterFailuresAndLeavesPayloadQueriesOnTheGeneralReader()
    {
        const string definition = "text Frame { Prefix: chars[2], Marker: literal '|', Tail: rest }; ";
        const string source = " from #schema.first() f cross apply PartialParse<Frame>(f.Text) p";
        const string sql = definition + "select p.BytesConsumed, p.ErrorField, p.IsSuccess" + source;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "a" },
            new() { Text = "ab|cd" },
            new() { Text = "ab!" },
            new() { Text = "ab|" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "partial metadata");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "__MusoqReadMetadata(");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEquivalent(
            new[] { "0/Prefix/False", "5//True", "2/Marker/False", "3//True" },
            rows.Select(row => $"{row.GetValue<int>(0)}/{row.GetValue<string>(1)}/{row.GetValue<bool>(2)}").ToArray()
        );

        foreach (var column in new[] { "p.ParsedFields.Prefix", "p.CompletedFields", "p.ErrorMessage" })
        {
            var general = InstanceCreator.CompileForInspection(
                definition + "select " + column + source,
                Guid.NewGuid().ToString(),
                provider,
                new TestsLoggerResolver(),
                options
            );
            Assert.DoesNotContain("partial metadata", general.PhysicalPlanText);
        }
    }

    [TestMethod]
    public void InheritedReaderResolvesOverridesBeforeDiscardingFields()
    {
        const string sql = """
            text Header { Prefix: chars[1], Code: chars[1] };
            text Extended extends Header { Code: chars[2] };
            text EventLine extends Extended { Body: rest };
            select p.Code from #schema.first() f cross apply TryParse<EventLine>(f.Text) p
            """;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "x12abc" },
            new() { Text = "y3" },
            new() { Text = "z45" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "reusable scalar reader");
        StringAssert.Contains(inspection.PhysicalPlanText, "Prefix=Discard");
        StringAssert.Contains(inspection.PhysicalPlanText, "Body=Discard");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEquivalent(new[] { "12", "45" }, rows.Select(row => row.GetValue<string>(0)).ToArray());
    }

    [TestMethod]
    public void NestedFixedFieldsUseIndependentValuesAndKeepTheShortInputFailure()
    {
        const string schema = "text Pair { Prefix: chars[1], Tag: chars[2] }; text Packet { Meta: Pair, Body: rest }; ";
        const string source = " from #schema.first() f cross apply TryParse<Packet>(f.Text) p";
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "a12first" },
            new() { Text = "b3" },
            new() { Text = "c34second" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        const string sql = schema + "select Count(*) as Hits" + source + " where p.Meta.Tag = '34'";
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "Body=Discard");
        StringAssert.Contains(inspection.PhysicalPlanText, "reusable scalar reader");
        Assert.DoesNotContain("PhysicalCteRef [fp as fp]", inspection.PhysicalPlanText);
        using var count = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var total = count.RunTable();
        Assert.AreEqual(1L, total.Single().GetValue<long>(0));

        using var projection = InstanceCreator.CompileForExecution(
            schema + "select p.Meta.Prefix, p.Meta.Tag" + source,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = projection.RunTable();
        CollectionAssert.AreEquivalent(
            new[] { "a12", "c34" },
            rows.Select(row => row.GetValue<string>(0) + row.GetValue<string>(1)).ToArray()
        );
    }

    [TestMethod]
    [DataRow("chars[2]")]
    [DataRow("Pair")]
    public void DiscardedRepetitionsStillValidateElementsAndConsumeTheTerminator(string element)
    {
        var sql =
            "text Pair { Value: chars[2] }; text RowData { Parts: repeat "
            + element
            + " until '!', Tail: rest }; select p.Tail from #schema.first() f cross apply TryParse<RowData>(f.Text) p";
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "!end" },
            new() { Text = "aabb!tail" },
            new() { Text = "x" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "Parts=Discard");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "CheckRepeatProgressStatus(");
        if (element == "Pair")
            StringAssert.Contains(inspection.GeneratedCSharpCode, "ParsePosition += 2;");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEquivalent(new[] { "end", "tail" }, rows.Select(r => r.GetValue<string>(0)).ToArray());
    }

    [TestMethod]
    public void ProjectedRepetitionKeepsAllElementsWithDiscardedTail()
    {
        const string sql = """
            text RowData { Parts: repeat chars[2] until '!', Tail: rest };
            select p.Parts from #schema.first() f cross apply Parse<RowData>(f.Text) p
            """;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "aabb!tail" },
        ]);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEqual(new[] { "aa", "bb" }, rows.Single().GetValue<string[]>(0));
    }

    [TestMethod]
    [DataRow("p.City = 'Roma'", 2L)]
    [DataRow("p.City is not null", 4L)]
    [DataRow("p.City like '%ña'", 1L, false)]
    [DataRow("p.City like '%ñ_'", 1L, false)]
    [DataRow("p.City like '%서울'", 1L)]
    [DataRow("p.City = 'never'", 0L)]
    public void SingleConsumerCountReadsScalarFieldsInTheApplyLoop(string predicate, long expected, bool fused = true)
    {
        var sql =
            "text Place { City: until '!', Extra: rest }; select Count(*) as Hits "
            + "from #schema.first() f cross apply TryParse<Place>(f.Text) p where "
            + predicate;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "Roma!x" },
            new() { Text = "bad" },
            new() { Text = "Roma!y" },
            new() { Text = "Peña!z" },
            new() { Text = "서울!" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "PhysicalSingleKeyAggregate");
        Assert.AreEqual(
            !fused,
            inspection.PhysicalPlanText.Contains("PhysicalCteRef [fp as fp]", StringComparison.Ordinal)
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "ReaderBuffer");
        if (fused)
            Assert.DoesNotContain("AppendRow [apply_", inspection.ExecutionPlanText);
        StringAssert.Contains(inspection.PhysicalPlanText, "PhysicalFilter");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        Assert.AreEqual(expected, rows.Single().GetValue<long>(0));
    }

    [TestMethod]
    public void MixedReaderValidatesUnusedFieldsAndMeasuresBorrowedRanges()
    {
        const string sql = """
            text Parcel { Routing: chars[2], City: until '->', Value: pattern '[0-9]+', Note: rest };
            select Length(p.City), p.Value from #schema.first() f cross apply TryParse<Parcel>(f.Text) p
            """;
        var provider = LibraryExecutionFixture.CreateProvider<TextEntity, BufferFlowLibrary>([
            new() { Text = "xyParis->70data" },
            new() { Text = "xx->8ok" },
            new() { Text = "!" },
            new() { Text = "xyRome" },
            new() { Text = "xxa->bad" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "Routing=Discard");
        StringAssert.Contains(inspection.PhysicalPlanText, "Note=Discard");
        StringAssert.Contains(inspection.PhysicalPlanText, "City=Length");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var rows = query.RunTable();
        CollectionAssert.AreEquivalent(
            new[] { "5-70", "0-8" },
            rows.Select(r => r.GetValue<int?>(0) + "-" + r.GetValue<string>(1)).ToArray()
        );
    }
}
