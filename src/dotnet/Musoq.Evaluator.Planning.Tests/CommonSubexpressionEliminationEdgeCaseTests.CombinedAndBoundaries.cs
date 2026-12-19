using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class CommonSubexpressionEliminationEdgeCaseTests
{
    #region Complex Combined Scenarios

    [TestMethod]
    public void WhenComplexQueryWithMultipleCsePatterns_ShouldReturnCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Name,\n"
            + "                Length(Name) as Len,\n"
            + "                ToUpper(Name) as Upper,\n"
            + "                CASE\n"
            + "                    WHEN Length(Name) > 4 THEN 'Very Long'\n"
            + "                    WHEN Length(Name) > 2 THEN 'Long'\n"
            + "                    ELSE 'Short'\n"
            + "                END as Category,\n"
            + "                Length(Name) * 10 as LenTimes10\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Length(Name) >= 2 AND ToUpper(Name) LIKE 'A%'\n"
            + "            ORDER BY Length(Name) DESC"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("a"),
                    new BasicEntity("ab"),
                    new BasicEntity("Xyz"),
                    new BasicEntity("Abcdef"),
                    new BasicEntity("ABC"),
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(3, table.Count);

        Assert.AreEqual("Abcdef", table[0].ReadValue(0));
        Assert.AreEqual(6, Convert.ToInt32(table[0].ReadValue(1)));
        Assert.AreEqual("ABCDEF", table[0].ReadValue(2));
        Assert.AreEqual("Very Long", table[0].ReadValue(3));
        Assert.AreEqual(60, Convert.ToInt32(table[0].ReadValue(4)));

        Assert.AreEqual("ABC", table[1].ReadValue(0));
        Assert.AreEqual(3, Convert.ToInt32(table[1].ReadValue(1)));
        Assert.AreEqual("ABC", table[1].ReadValue(2));
        Assert.AreEqual("Long", table[1].ReadValue(3));
        Assert.AreEqual(30, Convert.ToInt32(table[1].ReadValue(4)));

        Assert.AreEqual("ab", table[2].ReadValue(0));
        Assert.AreEqual(2, Convert.ToInt32(table[2].ReadValue(1)));
        Assert.AreEqual("AB", table[2].ReadValue(2));
        Assert.AreEqual("Short", table[2].ReadValue(3));
        Assert.AreEqual(20, Convert.ToInt32(table[2].ReadValue(4)));
    }

    [TestMethod]
    public void WhenSubqueryWithSameCsePattern_ShouldIsolateCorrectly()
    {
        const string query = (
            "\n"
            + "            SELECT Name, Length(Name) as Len\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Length(Name) > 2"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("AB"), new BasicEntity("ABCD"), new BasicEntity("XY")] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("ABCD", table[0].ReadValue(0));
        Assert.AreEqual(4, Convert.ToInt32(table[0].ReadValue(1)));
    }

    #endregion

    #region Boundary Values and Special Cases

    [TestMethod]
    public void WhenExpressionReturnsEmptyString_ShouldHandleCorrectly()
    {
        const string query = (
            "\n"
            + "            SELECT\n"
            + "                Name,\n"
            + "                Length(Name) as Len,\n"
            + "                Length(Name) * 2 as DoubleLlen\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Length(Name) >= 0"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity(""), new BasicEntity("A"), new BasicEntity("ABC")] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(3, table.Count);
        Assert.IsTrue(
            table.Any(row =>
                row.ReadValue(0) is string text && text.Length == 0 && Convert.ToInt32(row.ReadValue(1)) == 0
            )
        );
        Assert.IsTrue(table.Any(row => (string)row.ReadValue(0) == "A" && Convert.ToInt32(row.ReadValue(1)) == 1));
        Assert.IsTrue(table.Any(row => (string)row.ReadValue(0) == "ABC" && Convert.ToInt32(row.ReadValue(1)) == 3));
    }

    [TestMethod]
    public void WhenExpressionWithLargeValues_ShouldHandleCorrectly()
    {
        const string query = (
            "\n"
            + "            SELECT Population, Population * Population as Squared\n"
            + "            FROM #A.Entities()\n"
            + "            WHERE Population * Population > 1000000"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("A", 100), new BasicEntity("B", 1000), new BasicEntity("C", 10000)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(10000m, (decimal)table[0].ReadValue(0));
        Assert.AreEqual(100000000m, (decimal)table[0].ReadValue(1));
    }

    #endregion
}
