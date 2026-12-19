using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class PivotEdgeTests : BasicEntityTestBase
{
    [TestMethod]
    public void Pivot_WithNullPivotKey_ShouldMatchNullBucket()
    {
        const string query = (
            "pivot #A.Entities()\n"
            + "on Month in (null as Missing, 'Jan' as Jan)\n"
            + "using Count(*) as Orders\n"
            + "group by City\n"
            + "order by City"
        );

        var table = CreateAndRunVirtualMachine(query, CreateNullKeySources()).RunTable();

        Assert.AreEqual(1, table.Count);
        AssertColumn(table, 0, "City", typeof(string));
        AssertColumn(table, 1, "Missing", typeof(long));
        AssertColumn(table, 2, "Jan", typeof(long));
        Assert.AreEqual("NY", table[0].ReadValue(0));
        Assert.AreEqual(1L, table[0].ReadValue(1));
        Assert.AreEqual(1L, table[0].ReadValue(2));
    }

    [TestMethod]
    public void Pivot_WithDistinctAggregate_ShouldFilterBeforeDistinct()
    {
        const string query = (
            "pivot #A.Entities()\n"
            + "on Month in ('Jan' as Jan, 'Feb' as Feb)\n"
            + "using Count(distinct Name) as Customers\n"
            + "group by City\n"
            + "order by City"
        );

        var table = CreateAndRunVirtualMachine(query, CreateDistinctSources()).RunTable();

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("NY", table[0].ReadValue(0));
        Assert.AreEqual(2L, table[0].ReadValue(1));
        Assert.AreEqual(1L, table[0].ReadValue(2));
    }

    [TestMethod]
    public void Pivot_WithStringNumericAndDateValues_ShouldMatchAllLiteralKinds()
    {
        const string query = (
            "pivot #A.Entities()\n"
            + "on Month, Id, Time in (\n"
            + "    ('Jan', 1, '2024-01-01') as JanFirst,\n"
            + "    ('Feb', 2, '2024-01-02') as FebSecond\n"
            + ")\n"
            + "using Sum(Money) as Total"
        );

        var table = CreateAndRunVirtualMachine(query, CreateLiteralKindSources()).RunTable();

        Assert.AreEqual(1, table.Count);
        AssertColumn(table, 0, "JanFirst", typeof(decimal?));
        AssertColumn(table, 1, "FebSecond", typeof(decimal?));
        Assert.AreEqual(10m, table[0].ReadValue(0));
        Assert.AreEqual(20m, table[0].ReadValue(1));
    }

    [TestMethod]
    public void Pivot_WithMultipleMeasures_ShouldPreserveGeneratedColumnOrdering()
    {
        const string query = (
            "pivot #A.Entities()\n"
            + "on Month in ('Feb' as Feb, 'Jan' as Jan)\n"
            + "using Sum(Money) as Sales, Count(*) as Orders\n"
            + "group by City\n"
            + "order by City"
        );

        var table = CreateAndRunVirtualMachine(query, CreateOrderingSources()).RunTable();

        Assert.AreEqual(1, table.Count);
        AssertColumn(table, 0, "City", typeof(string));
        AssertColumn(table, 1, "Feb_Sales", typeof(decimal?));
        AssertColumn(table, 2, "Feb_Orders", typeof(long));
        AssertColumn(table, 3, "Jan_Sales", typeof(decimal?));
        AssertColumn(table, 4, "Jan_Orders", typeof(long));
        Assert.AreEqual("NY", table[0].ReadValue(0));
        Assert.AreEqual(20m, table[0].ReadValue(1));
        Assert.AreEqual(1L, table[0].ReadValue(2));
        Assert.AreEqual(10m, table[0].ReadValue(3));
        Assert.AreEqual(1L, table[0].ReadValue(4));
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateNullKeySources()
    {
        return CreateSingleSource(
            new BasicEntity { City = "NY", Month = null },
            new BasicEntity { City = "NY", Month = "Jan" }
        );
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateDistinctSources()
    {
        return CreateSingleSource(
            new BasicEntity
            {
                City = "NY",
                Month = "Jan",
                Name = "Alice",
            },
            new BasicEntity
            {
                City = "NY",
                Month = "Jan",
                Name = "Alice",
            },
            new BasicEntity
            {
                City = "NY",
                Month = "Jan",
                Name = "Bob",
            },
            new BasicEntity
            {
                City = "NY",
                Month = "Feb",
                Name = "Alice",
            }
        );
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateLiteralKindSources()
    {
        return CreateSingleSource(
            new BasicEntity
            {
                Month = "Jan",
                Id = 1,
                Time = new DateTime(2024, 1, 1),
                Money = 10m,
            },
            new BasicEntity
            {
                Month = "Feb",
                Id = 2,
                Time = new DateTime(2024, 1, 2),
                Money = 20m,
            },
            new BasicEntity
            {
                Month = "Jan",
                Id = 2,
                Time = new DateTime(2024, 1, 1),
                Money = 99m,
            }
        );
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateOrderingSources()
    {
        return CreateSingleSource(
            new BasicEntity
            {
                City = "NY",
                Month = "Jan",
                Money = 10m,
            },
            new BasicEntity
            {
                City = "NY",
                Month = "Feb",
                Money = 20m,
            }
        );
    }
}
