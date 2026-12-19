using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Converter;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Tests.Common;

namespace Musoq.Examples.DataSources.StructuredInputs.Tests;

[TestClass]
public sealed class StructuredInputCteTests
{
    [TestMethod]
    [DataRow(false, true)]
    [DataRow(true, true)]
    [DataRow(false, false)]
    [DataRow(true, false)]
    public void CorrelatedOuterApplyShouldReadTheStoredStructuralCte(bool inline, bool withOrdinality)
    {
        const string definitions = """
            with patterns as (
                select p.Id, p.Pattern from values {
                    (Id:'todo',Pattern:'TODO'),(Id:'todo',Pattern:'TODO'),(Id:'fixme',Pattern:'FIXME')
                } p
            )
            """;
        const string records =
            "array {(Id:'todo',Pattern:'TODO'),(Id:'todo',Pattern:'TODO'),(Id:'fixme',Pattern:'FIXME')}";
        var source = inline ? records : "patterns";
        var prefix = inline ? string.Empty : definitions;
        var ordinalProjection = withOrdinality ? "m.Ordinal" : "null::int as O";
        var ordinality = withOrdinality ? "with ordinality" : string.Empty;
        var sql = $$"""
            {{prefix}} select s.K, m.PatternId, {{ordinalProjection}}
            from values {(K:1,S:'TODO'),(K:2,S:'NONE'),(K:2,S:'NONE')} s
            outer apply #inputs.match(s.S, patterns: {{source}}) m {{ordinality}}
            """;
        using var compiled = Compile(sql, "structural-cte-outer-apply");
        using var table = compiled.RunTable();

        CollectionAssert.AreEquivalent(
            new (int, string?, int?)[]
            {
                (1, "todo", withOrdinality ? 0 : null),
                (1, "todo", withOrdinality ? 1 : null),
                (2, null, null),
                (2, null, null),
            },
            table
                .Rows.Select(row => ((int)row.ReadValue(0)!, (string?)row.ReadValue(1), (int?)row.ReadValue(2)))
                .ToArray()
        );
    }

    [TestMethod]
    [DataRow("", "direct")]
    [DataRow("order by p.Id", "direct")]
    [DataRow("", "wrapped")]
    [DataRow("", "inline")]
    public void StructuralAndHashJoinReadersShouldShareTheCompleteCte(string ordering, string form)
    {
        var definitions = $$"""
            with patterns as (
                select p.Id, p.Pattern from values {
                    (Id:'todo',Pattern:'TODO'),(Id:'todo',Pattern:'TODO'),(Id:'fixme',Pattern:'FIXME')
                } p {{ordering}}
            )
            """;
        var argument =
            form == "inline"
                ? "array {(Id:'todo',Pattern:'TODO'),(Id:'todo',Pattern:'TODO'),(Id:'fixme',Pattern:'FIXME')}"
                : "patterns";
        var transfer = $"#inputs.match('TODO FIXME', patterns: {argument})";
        var sql =
            form == "wrapped"
                ? $"""
                    {definitions}, matches as (select m.PatternId from {transfer} m)
                    select m.PatternId, p.Pattern from matches m inner join patterns p on m.PatternId = p.Id
                    """
                : $"""
                    {definitions}
                    select m.PatternId, p.Pattern
                    from {transfer} m
                    inner join patterns p on m.PatternId = p.Id
                    """;
        using var compiled = Compile(sql, "structural-cte-join-readers");
        using var table = compiled.RunTable();

        CollectionAssert.AreEquivalent(
            new[] { ("todo", "TODO"), ("todo", "TODO"), ("todo", "TODO"), ("todo", "TODO"), ("fixme", "FIXME") },
            table.Rows.Select(row => ((string)row.ReadValue(0)!, (string)row.ReadValue(1)!)).ToArray()
        );
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("where p.Pattern is not null")]
    public void SharedCteRetainsFieldsUsedOnlyByItsStructuralConsumer(string condition)
    {
        var sql = $$"""
            with patterns as (
                select p.Id, p.Pattern from values {
                    (Id:'todo',Pattern:'TODO'),(Id:'todo',Pattern:'TODO'),(Id:'fixme',Pattern:'FIXME')
                } p
            )
            select m.PatternId as Id, m.MatchText as Payload
            from #inputs.match('TODO FIXME', patterns: patterns) m
            union all
            select p.Id, null as Payload from patterns p {{condition}}
            """;
        using var compiled = Compile(sql, "structural-cte-fanout");
        using var table = compiled.RunTable();

        CollectionAssert.AreEquivalent(
            new (string, string?)[]
            {
                ("todo", "TODO"),
                ("todo", "TODO"),
                ("fixme", "FIXME"),
                ("todo", null),
                ("todo", null),
                ("fixme", null),
            },
            table.Rows.Select(row => ((string)row.ReadValue(0)!, (string?)row.ReadValue(1))).ToArray()
        );
    }

    [TestMethod]
    public void Sql_CteFilterPreservesOrderDuplicatesAndConstructorDefaults()
    {
        StructuredInputSourceCounters.Reset();
        const string query =
            "with patterns as ("
            + "select p.Id, p.Pattern from values { (Id: 'todo', Pattern: 'TODO'), (Id: 'todo', Pattern: 'TODO'), (Id: 'fixme', Pattern: 'FIXME') } p "
            + "where p.Id = 'todo') "
            + "select m.PatternId, m.MatchText from #inputs.match('TODO TODO', patterns: patterns) m";
        using var compiled = Compile(query, "structured-input-cte-filter");
        var table = compiled.RunTable();
        Assert.AreEqual(4, table.Rows.Count);
        Assert.AreEqual("todo", table.Rows[0].ReadValue(0));
        Assert.AreEqual("todo", table.Rows[1].ReadValue(0));
        Assert.AreEqual(1, StructuredInputSourceCounters.MatchConstructed);
    }

    [TestMethod]
    public void Sql_EmptyCteStillDemandsTypedSourceAndReturnsNoRows()
    {
        StructuredInputSourceCounters.Reset();
        const string query =
            "with numbers as ("
            + "select p.Value from values { (Value: 1), (Value: 2) } p where p.Value > 100) "
            + "select n.Value from #inputs.numbers(values: numbers) n";
        using var compiled = Compile(query, "structured-input-cte-empty");
        var table = compiled.RunTable();
        Assert.AreEqual(0, table.Rows.Count);
        Assert.AreEqual(1, StructuredInputSourceCounters.NumbersConstructed);
    }

    [TestMethod]
    public void Sql_GroupedCteBindsAsCompleteRelation()
    {
        StructuredInputSourceCounters.Reset();
        const string query =
            "with numbers as ("
            + "select p.Value from values { (Value: 1), (Value: 2) } p) "
            + "select n.Value from #inputs.numbers((numbers)) n";
        using var compiled = Compile(query, "structured-input-cte-grouped");
        var table = compiled.RunTable();
        CollectionAssert.AreEqual(new[] { 1, 2 }, table.Rows.Select(static row => (int)row.ReadValue(0)!).ToArray());
        Assert.AreEqual(1, StructuredInputSourceCounters.NumbersConstructed);
    }

    [TestMethod]
    public void Sql_UnionAllCteUsesOneTypedStoredRowRepresentationForStructuralArguments()
    {
        StructuredInputSourceCounters.Reset();
        const string query =
            "with patterns as ("
            + "select p.Id, p.Pattern, p.Mode from values { (Id: 'todo', Pattern: 'TODO', Mode: 'literal') } p "
            + "union all (Id, Pattern, Mode) "
            + "select q.Id, q.Pattern, q.Mode from values { (Id: 'fixme', Pattern: 'FIXME', Mode: 'literal') } q) "
            + "select m.PatternId, m.MatchText from #inputs.match('TODO FIXME', patterns: patterns) m";

        var inspection = InstanceCreator.CompileForInspection(
            query,
            "structured-input-cte-union-all-typed",
            new StructuredInputsSchemaProvider(),
            new NullLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );

        StringAssert.Contains(
            inspection.ExecutionPlanText,
            "StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0LeftRow0>]"
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "List<Cte0LeftRow0> cte0 = null!;");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "cte0 = new List<Cte0LeftRow0>");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "new Cte0LeftRow0((string)cte0RightRow.Id");
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("CastGeneratedRows<Cte0LeftRow0>", StringComparison.Ordinal)
        );

        using var compiled = Compile(query, "structured-input-cte-union-all-typed-execution");
        using var table = compiled.RunTable();
        CollectionAssert.AreEqual(
            new[] { "todo:TODO", "fixme:FIXME" },
            table.Rows.Select(static row => $"{row.ReadValue(0)}:{row.ReadValue(1)}").ToArray()
        );
        Assert.AreEqual(1, StructuredInputSourceCounters.MatchConstructed);
    }

    private static CompiledQuery Compile(string query, string name)
    {
        var build = InstanceCreator.CompileWithDiagnostics(
            query,
            name,
            new StructuredInputsSchemaProvider(),
            new NullLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        if (!build.Succeeded)
            Assert.Fail(
                build.CaughtException?.ToString()
                    ?? string.Join(
                        System.Environment.NewLine,
                        build.Diagnostics.Select(static diagnostic => diagnostic.ToString())
                    )
            );
        return build.CompiledQuery!;
    }

    private sealed class NullLoggerResolver : ILoggerResolver
    {
        public Microsoft.Extensions.Logging.ILogger ResolveLogger() => NullLogger.Instance;

        public Microsoft.Extensions.Logging.ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
    }
}
