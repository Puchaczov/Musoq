using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class AsOfJoinTests
{
    [TestMethod]
    public void WhenAsOfJoinWithGreaterOrEqual_ShouldReturnClosestMatch()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity { Name = "A1", Population = 100 },
                    new BasicEntity { Name = "A2", Population = 50 },
                    new BasicEntity { Name = "A3", Population = 10 },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity { Name = "B1", Population = 90 },
                    new BasicEntity { Name = "B2", Population = 40 },
                    new BasicEntity { Name = "B3", Population = 5 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Population", typeof(decimal))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["A1", 100m, "B1", 90m],
            ["A2", 50m, "B2", 40m],
            ["A3", 10m, "B3", 5m]
        );
    }

    [TestMethod]
    public void WhenAsOfJoinWithGreaterThan_ShouldReturnStrictlyLessMatch()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population > b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 50 }]
            },
            {
                "#B",
                [
                    new BasicEntity { Name = "B1", Population = 100 },
                    new BasicEntity { Name = "B2", Population = 50 },
                    new BasicEntity { Name = "B3", Population = 30 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Population", typeof(decimal))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", 100m, "B2", 50m], ["A2", 50m, "B3", 30m]);
    }

    [TestMethod]
    public void WhenAsOfJoinWithLessThanOrEqual_ShouldReturnClosestGreaterOrEqual()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population <= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 10 }, new BasicEntity { Name = "A2", Population = 50 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 20 }, new BasicEntity { Name = "B2", Population = 60 }]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Population", typeof(decimal))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", 10m, "B1", 20m], ["A2", 50m, "B2", 60m]);
    }

    [TestMethod]
    public void WhenAsOfJoinWithLessThan_ShouldReturnClosestStrictlyGreater()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population < b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 10 }, new BasicEntity { Name = "A2", Population = 50 }]
            },
            {
                "#B",
                [
                    new BasicEntity { Name = "B1", Population = 10 },
                    new BasicEntity { Name = "B2", Population = 50 },
                    new BasicEntity { Name = "B3", Population = 60 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Population", typeof(decimal))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", 10m, "B2", 50m], ["A2", 50m, "B3", 60m]);
    }

    [TestMethod]
    public void WhenAsOfJoinNoMatch_ShouldReturnEmpty()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    b.Name\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 1 }] },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table);
    }

    [TestMethod]
    public void WhenAsOfLeftJoinNoMatch_ShouldReturnLeftWithNulls()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    b.Name\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 1 }] },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", null]);
    }

    [TestMethod]
    public void WhenAsOfLeftJoinWithMatch_ShouldReturnClosestMatch()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 1 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 50 }, new BasicEntity { Name = "B2", Population = 200 }]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Population", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", 100m, "B1", 50m], ["A2", 1m, null, null]);
    }

    [TestMethod]
    public void WhenAsOfJoinWithEqualityAndInequality_ShouldPartitionByEqualityKey()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Country,\n"
            + "    a.Population,\n"
            + "    b.Name,\n"
            + "    b.Country,\n"
            + "    b.Population\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Country = b.Country and a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "US",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "UK",
                        Population = 80,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "US",
                        Population = 90,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Country = "US",
                        Population = 50,
                    },
                    new BasicEntity
                    {
                        Name = "B3",
                        Country = "UK",
                        Population = 70,
                    },
                    new BasicEntity
                    {
                        Name = "B4",
                        Country = "UK",
                        Population = 30,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Country", typeof(string)),
            ("Population", typeof(decimal)),
            ("Name", typeof(string)),
            ("Country", typeof(string)),
            ("Population", typeof(decimal))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["A1", "US", 100m, "B1", "US", 90m],
            ["A2", "UK", 80m, "B3", "UK", 70m]
        );
    }

    [TestMethod]
    public void WhenAsOfLeftJoinWithEqualityNoMatch_ShouldReturnNulls()
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    a.Country,\n"
            + "    b.Name\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Country = b.Country and a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "US",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "FR",
                        Population = 50,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "US",
                        Population = 90,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Country", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", "US", "B1"], ["A2", "FR", null]);
    }
}
