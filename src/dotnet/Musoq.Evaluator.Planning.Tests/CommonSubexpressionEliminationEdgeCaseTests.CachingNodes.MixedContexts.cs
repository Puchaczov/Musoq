using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class CommonSubexpressionEliminationEdgeCaseTests
{
    #region Mixed Column and Method Context Tests

    [TestMethod]
    public void WhenColumnPassedToMethodMultipleTimes_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Inc(Population),\n"
            + "                Inc(Population) * 2,\n"
            + "                Inc(Population) + Inc(Population)\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Inc(Population) > 50"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("Poland", 100), new BasicEntity("USA", 40)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(101m, table[0].ReadValue(0));
        Assert.AreEqual(202m, table[0].ReadValue(1));
        Assert.AreEqual(202m, table[0].ReadValue(2));
    }

    [TestMethod]
    public void WhenColumnUsedDirectlyAndPassedToMethod_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                Population + Inc(Population),\n"
            + "                Population * Inc(Population)\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Population > 50 AND Inc(Population) > 100"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("Poland", 100), new BasicEntity("USA", 50), new BasicEntity("UK", 60)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(100m, table[0].ReadValue(0));
        Assert.AreEqual(101m, table[0].ReadValue(1));
        Assert.AreEqual(201m, table[0].ReadValue(2));
        Assert.AreEqual(10100m, table[0].ReadValue(3));
    }

    [TestMethod]
    public void WhenMultipleColumnsPassedToSameMethod_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Inc(Population),\n"
            + "                Inc(Population) + 10,\n"
            + "                Money,\n"
            + "                Inc(Money)\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Inc(Population) > 0"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "Poland",
                        Population = 100,
                        Money = 50,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(101m, table[0].ReadValue(0));
        Assert.AreEqual(111m, table[0].ReadValue(1));
        Assert.AreEqual(50m, table[0].ReadValue(2));
        Assert.AreEqual(51m, table[0].ReadValue(3));
    }

    [TestMethod]
    public void WhenColumnInCaseWhenWithMethodCalls_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                CASE\n"
            + "                    WHEN Population > 150 AND Inc(Population) > 200 THEN 'High'\n"
            + "                    WHEN Population > 50 THEN 'Medium'\n"
            + "                    ELSE 'Low'\n"
            + "                END as Category,\n"
            + "                Inc(Population) * 2\n"
            + "            FROM #A.Entities()"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("Poland", 200), new BasicEntity("USA", 100), new BasicEntity("UK", 30)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(3, table.Count);

        var rows = table.OrderBy(r => (decimal)r.ReadValue(0)).ToList();
        Assert.AreEqual(30m, rows[0].ReadValue(0));
        Assert.AreEqual(31m, rows[0].ReadValue(1));
        Assert.AreEqual("Low", rows[0].ReadValue(2));
        Assert.AreEqual(62m, rows[0].ReadValue(3));

        Assert.AreEqual(100m, rows[1].ReadValue(0));
        Assert.AreEqual(101m, rows[1].ReadValue(1));
        Assert.AreEqual("Medium", rows[1].ReadValue(2));
        Assert.AreEqual(202m, rows[1].ReadValue(3));

        Assert.AreEqual(200m, rows[2].ReadValue(0));
        Assert.AreEqual(201m, rows[2].ReadValue(1));
        Assert.AreEqual("High", rows[2].ReadValue(2));
        Assert.AreEqual(402m, rows[2].ReadValue(3));
    }

    [TestMethod]
    public void WhenNestedMethodCallsWithColumn_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Inc(Population)),\n"
            + "                Inc(Inc(Population)) + Population\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Inc(Inc(Population)) > 100"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("Poland", 100)] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(100m, table[0].ReadValue(0));
        Assert.AreEqual(102m, table[0].ReadValue(1));
        Assert.AreEqual(202m, table[0].ReadValue(2));
    }

    [TestMethod]
    public void WhenColumnUsedInComplexArithmeticWithMethods_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                (Population + Inc(Population)) * 2,\n"
            + "                Population * Population + Inc(Population) * Inc(Population)\n"
            + "            FROM #A.Entities()"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("Poland", 10)] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(10m, table[0].ReadValue(0));
        Assert.AreEqual(11m, table[0].ReadValue(1));
        Assert.AreEqual(42m, table[0].ReadValue(2));
        Assert.AreEqual(221m, table[0].ReadValue(3));
    }

    [TestMethod]
    public void WhenMultipleColumnsWithMultipleMethods_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Country,\n"
            + "                Population,\n"
            + "                Concat(Country, '_test'),\n"
            + "                Inc(Population),\n"
            + "                Concat(Country, '_suffix'),\n"
            + "                Inc(Population) + Population\n"
            + "            FROM #A.Entities()"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("Poland", 100)] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("Poland", table[0].ReadValue(0));
        Assert.AreEqual(100m, table[0].ReadValue(1));
        Assert.AreEqual("Poland_test", table[0].ReadValue(2));
        Assert.AreEqual(101m, table[0].ReadValue(3));
        Assert.AreEqual("Poland_suffix", table[0].ReadValue(4));
        Assert.AreEqual(201m, table[0].ReadValue(5));
    }

    [TestMethod]
    public void WhenColumnUsedInWhereSelectAndOrderBy_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                Population * 2\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Population > 50 AND Inc(Population) < 200\n"
            + "            ORDER BY Population DESC"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Poland", 100),
                    new BasicEntity("USA", 150),
                    new BasicEntity("UK", 50),
                    new BasicEntity("France", 250),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count);

        Assert.AreEqual(150m, table[0].ReadValue(0));
        Assert.AreEqual(151m, table[0].ReadValue(1));
        Assert.AreEqual(300m, table[0].ReadValue(2));

        Assert.AreEqual(100m, table[1].ReadValue(0));
        Assert.AreEqual(101m, table[1].ReadValue(1));
        Assert.AreEqual(200m, table[1].ReadValue(2));
    }

    [TestMethod]
    public void WhenSameColumnPassedToDifferentMethods_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                ToString(Population),\n"
            + "                Abs(Population - 150)\n"
            + "            FROM #A.Entities()"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("Poland", 100), new BasicEntity("USA", 200)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count);

        var rows = table.OrderBy(r => (decimal)r.ReadValue(0)).ToList();
        Assert.AreEqual(100m, rows[0].ReadValue(0));
        Assert.AreEqual(101m, rows[0].ReadValue(1));
        Assert.AreEqual("100", rows[0].ReadValue(2));
        Assert.AreEqual(50m, rows[0].ReadValue(3));

        Assert.AreEqual(200m, rows[1].ReadValue(0));
        Assert.AreEqual(201m, rows[1].ReadValue(1));
        Assert.AreEqual("200", rows[1].ReadValue(2));
        Assert.AreEqual(50m, rows[1].ReadValue(3));
    }

    [TestMethod]
    public void WhenColumnExpressionPassedToMethod_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Population + 10,\n"
            + "                Inc(Population + 10),\n"
            + "                Inc(Population + 10) * 2\n"
            + "            FROM #A.Entities()"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("Poland", 100)] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(100m, table[0].ReadValue(0));
        Assert.AreEqual(110m, table[0].ReadValue(1));
        Assert.AreEqual(111m, table[0].ReadValue(2));
        Assert.AreEqual(222m, table[0].ReadValue(3));
    }

    [TestMethod]
    public void WhenMixedColumnMethodAndLiterals_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Population,\n"
            + "                Inc(Population),\n"
            + "                Population + 100 + Inc(Population) + 50,\n"
            + "                (Population * 2) + (Inc(Population) * 3) + 1000\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Population + Inc(Population) > 100"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("Poland", 100)] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(100m, table[0].ReadValue(0));
        Assert.AreEqual(101m, table[0].ReadValue(1));
        Assert.AreEqual(351m, table[0].ReadValue(2));
        Assert.AreEqual(1503m, table[0].ReadValue(3));
    }

    #endregion
}
