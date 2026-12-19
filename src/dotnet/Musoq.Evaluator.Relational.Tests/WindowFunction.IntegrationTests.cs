using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class WindowFunctionIntegrationTests : BasicEntityTestBase
{
    [TestMethod]
    public void WhenWindowInsideCte_ShouldAllowFilteringByRowNumber()
    {
        var query = (
            "\n"
            + "            with ranked as (\n"
            + "                select Name, RowNumber() over (order by Name) as RowNum from #A.entities()\n"
            + "            )\n"
            + "            select Name, RowNum from ranked where RowNum <= 2"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity("Charlie"), new BasicEntity("Alice"), new BasicEntity("Bob"), new BasicEntity("Diana")]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Alice", 1L], ["Bob", 2L]);
    }

    [TestMethod]
    public void WhenWindowOverCteSource_ShouldComputeWindowValues()
    {
        var query = (
            "\n"
            + "            with p as (\n"
            + "                select City, Country from #A.entities()\n"
            + "            )\n"
            + "                select City, Country, RowNumber() over (order by City) as RowNum from p"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("MUNICH", "GERMANY", 350),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("RowNum", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["BERLIN", "GERMANY", 1L],
            ["MUNICH", "GERMANY", 2L],
            ["WARSAW", "POLAND", 3L]
        );
    }

    [TestMethod]
    public void WhenWindowOverAggregatedCte_ShouldComputeRunningTotal()
    {
        var query = (
            "\n"
            + "            with agg as (\n"
            + "                select City, Sum(Population) as CityPop from #A.entities() group by City\n"
            + "            )\n"
            + "            select City, CityPop, Sum(CityPop) over (order by City) as RunningPop from agg"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice") { City = "Berlin", Population = 100 },
                    new BasicEntity("Bob") { City = "Berlin", Population = 200 },
                    new BasicEntity("Charlie") { City = "Munich", Population = 300 },
                    new BasicEntity("Diana") { City = "Warsaw", Population = 150 },
                    new BasicEntity("Eve") { City = "Warsaw", Population = 250 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("CityPop", typeof(decimal?)),
            ("RunningPop", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Berlin", 300m, 300m],
            ["Munich", 300m, 600m],
            ["Warsaw", 400m, 1000m]
        );
    }

    [TestMethod]
    public void WhenWindowOverInnerJoin_ShouldNumberJoinedRows()
    {
        var query = (
            "\n"
            + "            select a.Name, b.City, RowNumber() over (order by a.Name) as RowNum\n"
            + "            from #A.entities() a\n"
            + "            inner join #B.entities() b on a.Id = b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice") { Id = 1 },
                    new BasicEntity("Bob") { Id = 2 },
                    new BasicEntity("Charlie") { Id = 3 },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("x") { Id = 1, City = "NYC" },
                    new BasicEntity("y") { Id = 2, City = "LA" },
                    new BasicEntity("z") { Id = 4, City = "SF" },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("RowNum", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Alice", "NYC", 1L], ["Bob", "LA", 2L]);
    }

    [TestMethod]
    public void WhenJoinWindowFrameHasDuplicateKeys_ShouldPreserveResultsForShuffledInputs()
    {
        const string query = (
            "\n"
            + "            select a.Name, b.City,\n"
            + "                   Sum(a.Population) over (order by a.Name rows between 1 preceding and current row) as RunSum\n"
            + "            from #A.entities() a\n"
            + "            inner join #A.entities() b on a.Id = b.Id"
        );

        var ascending = new[]
        {
            new BasicEntity("A")
            {
                Id = 1,
                City = "X",
                Population = 10,
            },
            new BasicEntity("B")
            {
                Id = 1,
                City = "X",
                Population = 20,
            },
            new BasicEntity("C")
            {
                Id = 2,
                City = "Y",
                Population = 30,
            },
        };
        var shuffled = new[] { ascending[2], ascending[1], ascending[0] };

        foreach (var entities in new[] { ascending, shuffled })
        {
            var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", entities } };

            var vm = CreateAndRunVirtualMachine(query, sources);
            var table = vm.RunTable(TestContext.CancellationToken);

            TableMaterializationTestHelper.AssertColumns(
                table,
                ("Name", typeof(string)),
                ("City", typeof(string)),
                ("RunSum", typeof(decimal?))
            );
            TableMaterializationTestHelper.AssertRowsUnordered(
                table,
                ["A", "X", 10m],
                ["A", "X", 20m],
                ["B", "X", 30m],
                ["B", "X", 40m],
                ["C", "Y", 50m]
            );
        }
    }

    [TestMethod]
    public void WhenWindowPartitionByJoinedColumn_ShouldPartitionCorrectly()
    {
        var query = (
            "\n"
            + "            select a.Name, b.City, RowNumber() over (partition by b.City order by a.Name) as RowNum\n"
            + "            from #A.entities() a\n"
            + "            inner join #B.entities() b on a.Id = b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice") { Id = 1 },
                    new BasicEntity("Bob") { Id = 2 },
                    new BasicEntity("Charlie") { Id = 3 },
                    new BasicEntity("Diana") { Id = 4 },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("x") { Id = 1, City = "NYC" },
                    new BasicEntity("y") { Id = 2, City = "LA" },
                    new BasicEntity("z") { Id = 3, City = "NYC" },
                    new BasicEntity("w") { Id = 4, City = "LA" },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("RowNum", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Alice", "NYC", 1L],
            ["Charlie", "NYC", 2L],
            ["Bob", "LA", 1L],
            ["Diana", "LA", 2L]
        );
    }

    [TestMethod]
    public void WhenOuterOrderByWindowAlias_ShouldSortByWindowResult()
    {
        var query = (
            "\n"
            + "            select Name, RowNumber() over (order by Name) as RowNum\n"
            + "            from #A.entities()\n"
            + "            order by RowNum desc"
        );

        var sources = CreateSingleSource(new BasicEntity("Alice"), new BasicEntity("Bob"), new BasicEntity("Charlie"));

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Charlie", 3L], ["Bob", 2L], ["Alice", 1L]);
    }

    [TestMethod]
    public void WhenWindowWithSkip_ShouldSkipRows()
    {
        var query = (
            "\n"
            + "            select Name, RowNumber() over (order by Name) as RowNum\n"
            + "            from #A.entities()\n"
            + "            skip 1"
        );

        var sources = CreateSingleSource(new BasicEntity("Alice"), new BasicEntity("Bob"), new BasicEntity("Charlie"));

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Bob", 2L], ["Charlie", 3L]);
    }

    [TestMethod]
    public void WhenWindowWithTake_ShouldLimitRows()
    {
        var query = (
            "\n"
            + "            select Name, RowNumber() over (order by Name) as RowNum\n"
            + "            from #A.entities()\n"
            + "            take 2"
        );

        var sources = CreateSingleSource(new BasicEntity("Alice"), new BasicEntity("Bob"), new BasicEntity("Charlie"));

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Alice", 1L], ["Bob", 2L]);
    }

    [TestMethod]
    public void WhenWindowWithSkipAndTake_ShouldPaginate()
    {
        var query = (
            "\n"
            + "            select Name, RowNumber() over (order by Name) as RowNum\n"
            + "            from #A.entities()\n"
            + "            order by RowNum asc\n"
            + "            skip 1\n"
            + "            take 1"
        );

        var sources = CreateSingleSource(new BasicEntity("Alice"), new BasicEntity("Bob"), new BasicEntity("Charlie"));

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Bob", 2L]);
    }

    [TestMethod]
    public void WhenDistinctWithWindow_ShouldDeduplicateWindowResults()
    {
        var query = (
            "\n"
            + "            select distinct City, Count(Name) over (partition by City) as CityCount\n"
            + "            from #A.entities()"
        );

        var sources = CreateSingleSource(
            new BasicEntity("Alice") { City = "LA" },
            new BasicEntity("Bob") { City = "NYC" },
            new BasicEntity("Charlie") { City = "LA" },
            new BasicEntity("Diana") { City = "NYC" },
            new BasicEntity("Eve") { City = "NYC" }
        );

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("CityCount", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["LA", 2L], ["NYC", 3L]);
    }

    [TestMethod]
    public void WhenCaseWhenOnWindowResult_ShouldEvaluateCorrectly()
    {
        var query = (
            "\n"
            + "            select Name,\n"
            + "                   RowNumber() over (order by Name) as RowNum,\n"
            + "                   case when RowNumber() over (order by Name) <= 2 then 'Top' else 'Bottom' end as Category\n"
            + "            from #A.entities()"
        );

        var sources = CreateSingleSource(
            new BasicEntity("Alice"),
            new BasicEntity("Bob"),
            new BasicEntity("Charlie"),
            new BasicEntity("Diana")
        );

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("RowNum", typeof(long)),
            ("Category", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Alice", 1L, "Top"],
            ["Bob", 2L, "Top"],
            ["Charlie", 3L, "Bottom"],
            ["Diana", 4L, "Bottom"]
        );
    }

    [TestMethod]
    public void WhenReorderedSyntaxWithWindow_ShouldWork()
    {
        var query = "from #A.entities() select Name, RowNumber() over (order by Name) as RowNum";

        var sources = CreateSingleSource(new BasicEntity("Charlie"), new BasicEntity("Alice"), new BasicEntity("Bob"));

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RowNum", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Alice", 1L], ["Bob", 2L], ["Charlie", 3L]);
    }

    [TestMethod]
    public void WhenWindowOverUnionCte_ShouldNumberCombinedRows()
    {
        var query = (
            "\n"
            + "            with combined as (\n"
            + "                select City, Country from #A.entities()\n"
            + "                union (Country, City)\n"
            + "                select City, Country from #B.entities()\n"
            + "            )\n"
            + "            select City, Country, RowNumber() over (order by City) as rn from combined"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500), new BasicEntity("BERLIN", "GERMANY", 250)] },
            { "#B", [new BasicEntity("MUNICH", "GERMANY", 350), new BasicEntity("PARIS", "FRANCE", 200)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("rn", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["BERLIN", "GERMANY", 1L],
            ["MUNICH", "GERMANY", 2L],
            ["PARIS", "FRANCE", 3L],
            ["WARSAW", "POLAND", 4L]
        );
    }

    [TestMethod]
    public void WhenFrameOverCteWithOrderBy_ShouldComputeRunningSum()
    {
        var query = (
            "\n"
            + "            with data as (\n"
            + "                select Name, Population from #A.entities()\n"
            + "            )\n"
            + "            select Name,\n"
            + "                   Sum(Population) over (order by Name rows between unbounded preceding and current row) as RunSum\n"
            + "            from data\n"
            + "            order by Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Charlie") { Population = 300 },
                    new BasicEntity("Alice") { Population = 100 },
                    new BasicEntity("Bob") { Population = 200 },
                    new BasicEntity("Diana") { Population = 400 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("RunSum", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Alice", 100m],
            ["Bob", 300m],
            ["Charlie", 600m],
            ["Diana", 1000m]
        );
    }

    [TestMethod]
    public void WhenQualifyWithCteAndWindow_ShouldFilterInsideCte()
    {
        var query = (
            "\n"
            + "            with top2 as (\n"
            + "                select Name, City, RowNumber() over (partition by City order by Name) as rn\n"
            + "                from #A.entities()\n"
            + "                qualify RowNumber() over (partition by City order by Name) <= 2\n"
            + "            )\n"
            + "            select Name, City, rn from top2 order by City, rn"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice") { City = "LA" },
                    new BasicEntity("Bob") { City = "LA" },
                    new BasicEntity("Charlie") { City = "LA" },
                    new BasicEntity("Diana") { City = "NYC" },
                    new BasicEntity("Eve") { City = "NYC" },
                    new BasicEntity("Frank") { City = "NYC" },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("rn", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Alice", "LA", 1L],
            ["Bob", "LA", 2L],
            ["Diana", "NYC", 1L],
            ["Eve", "NYC", 2L]
        );
    }

    [TestMethod]
    public void WhenWindowWithJoinAndOrderByAlias_ShouldSortCorrectly()
    {
        var query = (
            "\n"
            + "            select a.Name, b.City,\n"
            + "                   RowNumber() over (order by a.Name) as rn\n"
            + "            from #A.entities() a\n"
            + "            inner join #B.entities() b on a.Id = b.Id\n"
            + "            order by rn desc"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice") { Id = 1 },
                    new BasicEntity("Bob") { Id = 2 },
                    new BasicEntity("Charlie") { Id = 3 },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("x") { Id = 1, City = "NYC" },
                    new BasicEntity("y") { Id = 2, City = "LA" },
                    new BasicEntity("z") { Id = 3, City = "SF" },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("rn", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Charlie", "SF", 3L],
            ["Bob", "LA", 2L],
            ["Alice", "NYC", 1L]
        );
    }
}
