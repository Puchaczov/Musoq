using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    public void WhenInSubquery_WithNumericColumn_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT a.City FROM #A.entities() a\n"
            + "            WHERE a.Population IN (SELECT b.Population FROM #B.entities() b)"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            { "#B", [new BasicEntity("X", "Y", 500), new BasicEntity("X", "Y", 300)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["WARSAW"], ["PARIS"]);
    }

    [TestMethod]
    public void WhenNotInSubquery_WithNumericColumn_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT a.City FROM #A.entities() a\n"
            + "            WHERE a.Population NOT IN (SELECT b.Population FROM #B.entities() b)"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            { "#B", [new BasicEntity("X", "Y", 500), new BasicEntity("X", "Y", 300)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["BERLIN"]);
    }

    [TestMethod]
    public void WhenInSubquery_WithOrderBy_ShouldPreserveOrder()
    {
        var query = (
            "\n"
            + "            SELECT a.City FROM #A.entities() a\n"
            + "            WHERE a.City IN (SELECT b.City FROM #B.entities() b)\n"
            + "            ORDER BY a.City ASC"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["BERLIN"], ["PARIS"], ["WARSAW"]);
    }

    [TestMethod]
    public void WhenInSubquery_WithSkipTake_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT a.City FROM #A.entities() a\n"
            + "            WHERE a.City IN (SELECT b.City FROM #B.entities() b)\n"
            + "            ORDER BY a.City ASC\n"
            + "            SKIP 1 TAKE 1"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["PARIS"]);
    }

    [TestMethod]
    public void WhenInSubquery_WithGroupByInOuterQuery_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT a.Country, Count(a.Country) FROM #A.entities() a\n"
            + "            WHERE a.City IN (SELECT b.City FROM #B.entities() b)\n"
            + "            GROUP BY a.Country"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Country", typeof(string)),
            ("Count(a.Country)", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["POLAND", 2L], ["GERMANY", 1L]);
    }

    [TestMethod]
    public void WhenInSubquery_WithHavingInOuterQuery_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT a.Country, Count(a.Country) FROM #A.entities() a\n"
            + "            WHERE a.City IN (SELECT b.City FROM #B.entities() b)\n"
            + "            GROUP BY a.Country\n"
            + "            HAVING Count(a.Country) > 1"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                    new BasicEntity("PARIS", "FRANCE", 300),
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Country", typeof(string)),
            ("Count(a.Country)", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["POLAND", 2L]);
    }

    [TestMethod]
    public void WhenInSubquery_WithDistinctInOuterQuery_ShouldWork()
    {
        var query = (
            "\n"
            + "            SELECT DISTINCT a.Country FROM #A.entities() a\n"
            + "            WHERE a.City IN (SELECT b.City FROM #B.entities() b)"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("WARSAW", "POLAND", 500),
                    new BasicEntity("KRAKOW", "POLAND", 400),
                    new BasicEntity("BERLIN", "GERMANY", 250),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["POLAND"], ["GERMANY"]);
    }
}
