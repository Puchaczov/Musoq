using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class GlobalCountCodeGenerationTests
{
    [TestMethod]
    [DataRow("Count(*)")]
    [DataRow("Count(1)")]
    [DataRow("Count(42)")]
    [DataRow("Count('present')")]
    public void ConstantCountUsesArrayCardinalityAndRetainsIndexerFallback(string expression)
    {
        var code = Inspect($"select {expression} as Total from #A.entities() a");
        Assert.Contains("ArrayChunkRows.TryGetCount(", code);
        Assert.Contains("aChunk[aIndex]", code);
        Assert.Contains("checked(", code);
    }

    [TestMethod]
    [DataRow("select Count(a.Name) as Total from #A.entities() a")]
    [DataRow("select Count(distinct a.Name) as Total from #A.entities() a")]
    [DataRow("select a.City, Count(1) as Total from #A.entities() a group by a.City")]
    [DataRow("select Count(1) as Total, Sum(a.Population) as Amount from #A.entities() a")]
    [DataRow("select Count(1) filter (where a.Population > 0) as Total from #A.entities() a")]
    public void RowDependentOrMultipleAggregatesDoNotCountWholeChunks(string sql)
    {
        Assert.IsFalse(Inspect(sql).Contains("ArrayChunkRows.TryGetCount(", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("Count(1)", "a.Id = 0")]
    [DataRow("Count(*)", "a.Id >= 12")]
    [DataRow("Count('x')", "0 < a.Id")]
    public void FilteredCountAccumulatesArrayMatchesLocally(string count, string predicate)
    {
        var code = Inspect($"select {count} as Total from #A.entities() a where {predicate}");
        Assert.Contains("aChunkMatches", code);
        Assert.Contains("aChunkArray[", code);
        Assert.Contains("aChunk[aIndex]", code);
        Assert.Contains("checked(", code);
        Assert.IsFalse(code.Contains("ArrayChunkRows.TryGetCount(", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("a.NullableValue = 1")]
    [DataRow("a.Id % 2 = 1")]
    [DataRow("a.Population > 0")]
    public void MoreComplexConditionsRetainGeneralLoop(string predicate) =>
        Assert.IsFalse(
            Inspect($"select Count(1) as Total from #A.entities() a where {predicate}")
                .Contains("aChunkMatches", StringComparison.Ordinal)
        );

    private static string Inspect(string sql) =>
        InstanceCreator
            .CompileForInspection(
                sql,
                "GlobalCounts",
                new BasicSchemaProvider<BasicEntity>(
                    new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = Array.Empty<BasicEntity>() }
                ),
                new TestsLoggerResolver()
            )
            .GeneratedCSharpCode;
}
