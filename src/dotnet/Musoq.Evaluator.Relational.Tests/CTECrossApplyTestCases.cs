using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed class EmptySourceEntity { }

[global::Musoq.Tests.Common.CultureTestClass]
public class CteCrossApplyTestCases : GenericEntityTestBase
{
    [TestMethod]
    public void CTE_WithCrossApply_ShouldNotThrowKeyNotFoundException()
    {
        const string query = (
            "\n"
            + "            with testX as ( \n"
            + "                select 'to jest test' as Text \n"
            + "                from #schema.first() a \n"
            + "            ) \n"
            + "            select t.Text as Text, t2.Value as Value \n"
            + "            from testX t \n"
            + "            cross apply t.Split(t.Text, ' ') t2"
        );

        var firstSource = new EmptySourceEntity[1] { new() };
        var vm = CreateAndRunVirtualMachine(query, firstSource);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.IsNotNull(table);
        Assert.AreEqual(2, table.Columns.Count());
        Assert.AreEqual("Text", table.Columns.ElementAt(0).ColumnName);
        Assert.AreEqual("Value", table.Columns.ElementAt(1).ColumnName);

        Assert.AreEqual(3, table.Count);

        Assert.IsTrue(table.Any(row => (string)row.ReadValue(0) == "to jest test" && (string)row.ReadValue(1) == "to"));

        Assert.IsTrue(
            table.Any(row => (string)row.ReadValue(0) == "to jest test" && (string)row.ReadValue(1) == "jest")
        );

        Assert.IsTrue(
            table.Any(row => (string)row.ReadValue(0) == "to jest test" && (string)row.ReadValue(1) == "test")
        );
    }

    [TestMethod]
    public void CTE_WithCrossApply_UsingSystemDual_ShouldNotThrowKeyNotFoundException()
    {
        const string query = (
            "\n"
            + "            with testX as ( \n"
            + "                select 'Hello World' as Text \n"
            + "                from #schema.first() \n"
            + "            ) \n"
            + "            select t.Text as Text, t2.Value as Value \n"
            + "            from testX t \n"
            + "            cross apply t.Split(t.Text, ' ') t2"
        );

        var firstSource = new EmptySourceEntity[1] { new() };
        var vm = CreateAndRunVirtualMachine(query, firstSource);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.IsNotNull(table);
        Assert.AreEqual(2, table.Columns.Count());
        Assert.AreEqual("Text", table.Columns.ElementAt(0).ColumnName);
        Assert.AreEqual("Value", table.Columns.ElementAt(1).ColumnName);

        Assert.AreEqual(2, table.Count);

        Assert.IsTrue(
            table.Any(row => (string)row.ReadValue(0) == "Hello World" && (string)row.ReadValue(1) == "Hello")
        );

        Assert.IsTrue(
            table.Any(row => (string)row.ReadValue(0) == "Hello World" && (string)row.ReadValue(1) == "World")
        );
    }
}
