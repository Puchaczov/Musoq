using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class FilterOnAggregateTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("1 + Count(*) filter (where N=1)", 2L)]
    [DataRow("Count(*) filter (where N=1) + 2 * Count(*) filter (where N=2)", 3L)]
    [DataRow("case when Count(*) filter (where N=1) > 0 then Count(*) filter (where N=2) else 10 end", 1L)]
    public void FilteredAggregateInsideProjection_ShouldPreserveSurroundingOperands(string expression, long expected)
    {
        var sql = $"select {expression} as S from values {{ (N: 1), (N: 2), (N: null) }} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [expected]);
    }

    [TestMethod]
    public void FilteredAggregateValues_ShouldExcludeRowsRatherThanSubstituteNull()
    {
        const string query =
            "select AggregateValues(Name) filter (where Name = 'a') as Value from values { (Name: 'a'), (Name: 'b') } v";

        using var compiled = CreateAndRunVirtualMachine(query, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["a"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void FilteredAggregate_ShouldNotEvaluateExcludedFailingArgument(bool stabilityAwareReuse)
    {
        const string query =
            "select Sum(TextValue::int) filter (where Admit) as Value from values { (TextValue: '7', Admit: true), (TextValue: 'invalid', Admit: false) } v";

        using var compiled = CreateAndRunVirtualMachine(
            query,
            new Dictionary<string, IEnumerable<BasicEntity>>(),
            TestCompilationOptions.WithStabilityAwareScalarReuse(stabilityAwareReuse)
        );
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [7]);
        TableMaterializationTestHelper.AssertColumns(table, ("Value", typeof(int?)));
    }

    [TestMethod]
    public void FilteredAggregate_NullPredicate_ShouldNotEvaluateArgument()
    {
        const string query =
            "select Sum(TextValue::int) filter (where TextValue = null) as Value from values { (TextValue: 'invalid') } v";

        using var compiled = CreateAndRunVirtualMachine(query, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { null });
    }

    [TestMethod]
    public void FilteredWindowAggregate_ShouldNotEvaluateExcludedFailingArgument()
    {
        const string query =
            "select Sum(TextValue::int) filter (where Admit) over () as Value from values { (TextValue: '7', Admit: true), (TextValue: 'invalid', Admit: false) } v";

        using var compiled = CreateAndRunVirtualMachine(query, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [7], [7]);
    }

    [TestMethod]
    [TestProperty("CandidateId", "P1-090")]
    public void FilteredCount_InlineValues_ShouldCountMatchingRowsAsInt64()
    {
        const string query =
            "select Count(N) filter (where N > 1) as FilteredCount from values { (N: 1), (N: 2), (N: 3) } v";

        using var compiled = CreateAndRunVirtualMachine(query, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("FilteredCount", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [2L]);
    }

    private static Dictionary<string, IEnumerable<BasicEntity>> CreateCitySources()
    {
        return new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Warsaw", "Poland", 500),
                    new BasicEntity("Cracow", "Poland", 300),
                    new BasicEntity("Gdansk", "Poland", 100),
                    new BasicEntity("Berlin", "Germany", 400),
                    new BasicEntity("Munich", "Germany", 200),
                    new BasicEntity("Paris", "France", 600),
                    new BasicEntity("Lyon", "France", 150),
                ]
            },
        };
    }

    [TestMethod]
    public void WhenFilterOnCount_ShouldCountOnlyMatchingRows()
    {
        var query = "select Count(City) filter (where Population > 200) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [4L]);
    }

    [TestMethod]
    public void WhenFilterOnCountWildcard_ShouldCountOnlyMatchingRows()
    {
        var query = "select Count(*) filter (where Population > 200) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [4L]);
    }

    [TestMethod]
    public void WhenFilterOnCountWithoutArguments_ShouldCountOnlyMatchingRows()
    {
        var query = "select Count() filter (where Population > 200) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [4L]);
    }

    [TestMethod]
    public void WhenFilterOnCustomArgumentlessAggregate_ShouldFilterWithoutParserCountRewrite()
    {
        var query = "select CustomRowCount() filter (where Country = 'Germany') as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [2L]);
    }

    [TestMethod]
    public void WhenCustomArgumentlessAggregateUsesWildcard_ShouldResolveAsArgumentlessAggregate()
    {
        var query = "select CustomRowCount(*) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [7L]);
    }

    [TestMethod]
    public void WhenCustomArgumentlessAggregateUsesWildcardWithFilter_ShouldFilterRows()
    {
        var query = "select CustomRowCount(*) filter (where Country = 'France') as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [2L]);
    }

    [TestMethod]
    [DataRow("Sum")]
    [DataRow("ToUpper")]
    public void WhenCallableWithoutArgumentlessAggregateOverloadUsesWildcard_ShouldRemainInvalid(string function)
    {
        var query = $"select {function}(*) as Total from #A.Entities()";
        var sources = CreateCitySources();

        Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, sources));
    }

    [TestMethod]
    public void WhenFilterOnCountWildcardWithGroupBy_ShouldFilterWithinEachGroup()
    {
        var query = "select Country, Count(*) filter (where Population > 200) as C from #A.Entities() group by Country";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Poland", 2L], ["Germany", 1L], ["France", 1L]);
    }

    [TestMethod]
    public void WhenFilterOnCountWildcardMatchesNoRows_ShouldReturnZero()
    {
        var query = "select Count(*) filter (where Population > 9999) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [0L]);
    }

    [TestMethod]
    public void WhenEquivalentCountFilterForms_ShouldReturnSameCount()
    {
        var query = (
            "select\n"
            + "            Count() filter (where Population > 200) as CountNoArgs,\n"
            + "            Count(*) filter (where Population > 200) as CountStar,\n"
            + "            Count(City) filter (where Population > 200) as CountCity\n"
            + "            from #A.Entities()"
        );
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("CountNoArgs", typeof(long)),
            ("CountStar", typeof(long)),
            ("CountCity", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, [4L, 4L, 4L]);
    }

    [TestMethod]
    public void WhenFilterOnCountDistinct_ShouldCountDistinctMatchingValues()
    {
        var query = "select Count(distinct Country) filter (where Population > 200) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [3L]);
    }

    [TestMethod]
    public void WhenFilterOnSum_ShouldSumOnlyMatchingRows()
    {
        var query = "select Sum(Population) filter (where Country = 'Poland') as Total from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Total", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [900m]);
    }

    [TestMethod]
    public void WhenFilterOnMin_ShouldMinOnlyMatchingRows()
    {
        var query = "select Min(Population) filter (where Country = 'Germany') as Minimum from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Minimum", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [200m]);
    }

    [TestMethod]
    public void WhenFilterOnMax_ShouldMaxOnlyMatchingRows()
    {
        var query = "select Max(Population) filter (where Country = 'France') as Maximum from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Maximum", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [600m]);
    }

    [TestMethod]
    public void WhenFilterOnAvg_ShouldAvgOnlyMatchingRows()
    {
        var query = "select Avg(Population) filter (where Country = 'Poland') as Average from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Average", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [300m]);
    }

    [TestMethod]
    public void WhenFilterWithGroupBy_ShouldFilterWithinEachGroup()
    {
        var query =
            "select Country, Count(City) filter (where Population > 200) as C from #A.Entities() group by Country";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Poland", 2L], ["Germany", 1L], ["France", 1L]);
    }

    [TestMethod]
    public void WhenFilterWithGroupByAndSum_ShouldSumFilteredWithinEachGroup()
    {
        var query =
            "select Country, Sum(Population) filter (where Population > 200) as S from #A.Entities() group by Country";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("S", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Poland", 800m],
            ["Germany", 400m],
            ["France", 600m]
        );
    }

    [TestMethod]
    public void WhenMultipleFiltersInSameSelect_ShouldApplyEachIndependently()
    {
        var query = (
            "select\n"
            + "            Count(City) filter (where Country = 'Poland') as PolandCount,\n"
            + "            Count(City) filter (where Country = 'Germany') as GermanyCount\n"
            + "            from #A.Entities()"
        );
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("PolandCount", typeof(long)),
            ("GermanyCount", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, [3L, 2L]);
    }

    [TestMethod]
    public void WhenMixedFilteredAndUnfilteredAggregates_ShouldWorkCorrectly()
    {
        var query = (
            "select\n"
            + "            Count(City) as TotalCount,\n"
            + "            Count(City) filter (where Population > 300) as LargeCount\n"
            + "            from #A.Entities()"
        );
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("TotalCount", typeof(long)), ("LargeCount", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [7L, 3L]);
    }

    [TestMethod]
    public void WhenFilterMatchesNoRows_ShouldReturnZeroOrNull()
    {
        var query = "select Count(City) filter (where Population > 9999) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [0L]);
    }

    [TestMethod]
    public void WhenFilterWithAndCondition_ShouldApplyBothConditions()
    {
        var query = "select Count(City) filter (where Population > 100 and Country = 'Poland') as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [2L]);
    }

    [TestMethod]
    public void WhenFilterWithOrCondition_ShouldApplyEitherCondition()
    {
        var query =
            "select Count(City) filter (where Country = 'Poland' or Country = 'France') as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [5L]);
    }

    [TestMethod]
    public void WhenFilterWithHaving_ShouldFilterThenHaving()
    {
        var query = (
            "select Country, Count(City) filter (where Population > 200) as C\n"
            + "                      from #A.Entities()\n"
            + "                      group by Country\n"
            + "                      having Count(City) filter (where Population > 200) >= 2"
        );
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Poland", 2L]);
    }

    [TestMethod]
    public void WhenFilterWithGroupByAndMixedAggregates_ShouldWorkCorrectly()
    {
        var query = (
            "select\n"
            + "            Country,\n"
            + "            Count(City) as TotalCities,\n"
            + "            Count(City) filter (where Population > 200) as LargeCities,\n"
            + "            Sum(Population) as TotalPop,\n"
            + "            Sum(Population) filter (where Population > 200) as LargePop\n"
            + "            from #A.Entities()\n"
            + "            group by Country"
        );
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Country", typeof(string)),
            ("TotalCities", typeof(long)),
            ("LargeCities", typeof(long)),
            ("TotalPop", typeof(decimal?)),
            ("LargePop", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Poland", 3L, 2L, 900m, 800m],
            ["Germany", 2L, 1L, 600m, 400m],
            ["France", 2L, 1L, 750m, 600m]
        );
    }

    [TestMethod]
    public void WhenFilterCaseInsensitive_ShouldWork()
    {
        var query = "select Count(City) FILTER (WHERE Population > 200) as C from #A.Entities()";
        var sources = CreateCitySources();

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [4L]);
    }

    [TestMethod]
    public void WhenFilterOnNonAggregateFunction_ShouldThrowMQ3051()
    {
        const string query = "select ToUpper(Name) filter (where Name = 'Alice') from #A.Entities()";

        var sources = CreateCitySources();

        var ex = Assert.Throws<MusoqQueryException>(() =>
        {
            var vm = CreateAndRunVirtualMachine(query, sources);
            vm.RunTable(TestContext.CancellationToken);
        });

        Assert.AreEqual(DiagnosticCode.MQ3051_FilterOnNonAggregate, ex.PrimaryEnvelope.Code);
    }
}
