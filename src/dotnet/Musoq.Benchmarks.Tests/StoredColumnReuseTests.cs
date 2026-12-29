using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class StoredColumnReuseTests
{
    private static readonly Scenario Reuse = ScenarioCatalog.Get("V_CpuReuse");

    [TestMethod]
    public void SharedBufferRequiresIndependentFiltersForEveryReader()
    {
        string Render(string sql) =>
            InstanceCreator
                .CompileForInspection(
                    sql,
                    "shared",
                    FixtureCatalog.Prepare(Reuse, 65).CreateSchemaProvider(),
                    BenchmarkLogger.Instance,
                    ExecutionSettings.Create(Reuse, 65)
                )
                .GeneratedCSharpCode;

        var code = Render(Reuse.Sql);
        StringAssert.Contains(code, ".Match0(");
        StringAssert.Contains(code, ".Match1(");
        StringAssert.Contains(code, "StoredTableColumnBuffer0 Slot0");
        var incompatible = Render(Reuse.Sql.Replace("b.P >= 3", "b.P / 2 >= 3", StringComparison.Ordinal));
        Assert.DoesNotContain("StoredTableColumnBuffer0 Slot0", incompatible);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(65)]
    [DataRow(1025)]
    public void OverlappingFiltersPreserveArmOrderAndDuplicatesAfterPartialReads(int count)
    {
        var sql = Reuse.Sql.Replace("a.P < 1", "a.P < 9", StringComparison.Ordinal);
        var fixture = FixtureCatalog.Prepare(Reuse, count);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            "shared",
            fixture.CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(Reuse, count)
        );
        var ids = Enumerable.Range(0, count).ToArray();
        var expected = ids.Where(i => i % 64 < 9).Concat(ids.Where(i => i % 64 >= 3)).ToArray();

        using (var prefix = query.Run().GetEnumerator())
        {
            Assert.AreEqual(count > 0, prefix.MoveNext());
            CollectionAssert.AreEqual(expected, query.Run().Select(r => r.GetValue<int>(0)).ToArray());
        }
        CollectionAssert.AreEqual(expected, query.Run().Select(r => r.GetValue<int>(0)).ToArray());
    }

    [TestMethod]
    public void FullProfileReadsBothArmsWithoutSharingPositions()
    {
        const int count = 1025;
        using var query = InstanceCreator.CompileForProfile(
            Reuse.Sql,
            "sharedprofile",
            FixtureCatalog.Prepare(Reuse, count).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            new CompilationOptions(instrumentationMode: QueryInstrumentationMode.Full)
        );
        var ids = Enumerable.Range(0, count).ToArray();
        var expected = ids.Where(i => i % 64 < 1).Concat(ids.Where(i => i % 64 >= 3)).ToArray();
        var profile = query.RunWithProfile();
        CollectionAssert.AreEqual(expected, profile.Rows.Select(r => r.GetValue<int>(0)).ToArray());
    }
}
