using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class ExploratoryCrossApplyBasicsTests
{
    #region Exploration 3: Cross Apply with Where Clause

    [TestMethod]
    public void Explore3_CrossApply_WithWhereOnAppliedAlias_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, t.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Tags t\n"
            + "            where t.Value = 'important'"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Tags = ["normal", "important", "other"],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", "important"]);
    }

    [TestMethod]
    public void Explore3_CrossApply_WithWhereOnMultipleAliases_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, t.Value, s.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Tags t\n"
            + "            cross apply p.Scores s\n"
            + "            where t.Value = 'a' and s.Value > 2"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Tags = ["a", "b"],
                Scores = [1, 2, 3, 4],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Value", typeof(string)),
            ("Value", typeof(int))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", "a", 3], ["John", "a", 4]);
    }

    #endregion

    #region Exploration 4: Cross Apply with Order By

    [TestMethod]
    public void Explore4_CrossApply_WithOrderByOnAppliedAlias_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, t.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Tags t\n"
            + "            order by t.Value asc"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Tags = ["zebra", "apple", "mango"],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["John", "apple"],
            ["John", "mango"],
            ["John", "zebra"]
        );
    }

    [TestMethod]
    public void Explore4_CrossApply_WithOrderByOnMultipleColumns_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, s.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Scores s\n"
            + "            order by p.Name desc, s.Value asc"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "Alice",
                Age = 25,
                Scores = [3, 1, 2],
            },
            new()
            {
                Name = "Bob",
                Age = 30,
                Scores = [6, 4, 5],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(int)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Bob", 4],
            ["Bob", 5],
            ["Bob", 6],
            ["Alice", 1],
            ["Alice", 2],
            ["Alice", 3]
        );
    }

    #endregion

    #region Exploration 15: Skip/Take with Cross Apply

    [TestMethod]
    public void Explore15_CrossApply_WithSkipTake_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, t.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Tags t\n"
            + "            skip 1 take 2"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Tags = ["a", "b", "c", "d"],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", "b"], ["John", "c"]);
    }

    [TestMethod]
    public void Explore15_CrossApply_WithOrderByAndSkipTake_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, s.Value\n"
            + "            from #schema.first() p\n"
            + "            cross apply p.Scores s\n"
            + "            order by s.Value desc\n"
            + "            skip 1 take 3"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Scores = [10, 50, 30, 40, 20],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(int)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", 40], ["John", 30], ["John", 20]);
    }

    #endregion

    #region Exploration 19: Order items cross apply

    [TestMethod]
    public void Explore19_CrossApply_OrderItems_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select o.OrderId, o.CustomerName, i.ProductName, i.Quantity\n"
            + "            from #schema.first() o\n"
            + "            cross apply o.Items i"
        );

        var orders = new List<Order>
        {
            new()
            {
                OrderId = 1,
                CustomerName = "John",
                Total = 100,
                Items =
                [
                    new OrderItem
                    {
                        ProductName = "Widget",
                        Quantity = 2,
                        Price = 25,
                    },
                    new OrderItem
                    {
                        ProductName = "Gadget",
                        Quantity = 1,
                        Price = 50,
                    },
                ],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, orders);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("OrderId", typeof(int)),
            ("CustomerName", typeof(string)),
            ("ProductName", typeof(string)),
            ("Quantity", typeof(int))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, "John", "Widget", 2], [1, "John", "Gadget", 1]);
    }

    [TestMethod]
    public void Explore19_CrossApply_OrderItemsWithAggregation_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select o.OrderId, Sum(i.Quantity * i.Price) as CalculatedTotal\n"
            + "            from #schema.first() o\n"
            + "            cross apply o.Items i\n"
            + "            group by o.OrderId"
        );

        var orders = new List<Order>
        {
            new()
            {
                OrderId = 1,
                CustomerName = "John",
                Total = 100,
                Items =
                [
                    new OrderItem
                    {
                        ProductName = "Widget",
                        Quantity = 2,
                        Price = 25,
                    },
                    new OrderItem
                    {
                        ProductName = "Gadget",
                        Quantity = 1,
                        Price = 50,
                    },
                ],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, orders);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("OrderId", typeof(int)),
            ("CalculatedTotal", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, [1, 100m]);
    }

    #endregion

    #region Exploration 20: Null handling edge cases

    [TestMethod]
    public void Explore20_CrossApply_WithNullPropertyInNestedObject_ShouldHandle()
    {
        const string query = (
            "\n"
            + "            select p.Name, a.City\n"
            + "            from #schema.first() p\n"
            + "            outer apply p.Addresses a"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Addresses = null,
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", null]);
    }

    [TestMethod]
    public void Explore20_CrossApply_WhereWithNullCheck_ShouldWork()
    {
        const string query = (
            "\n"
            + "            select p.Name, t.Value\n"
            + "            from #schema.first() p\n"
            + "            outer apply p.Tags t\n"
            + "            where t.Value is not null"
        );

        var source = new List<Person>
        {
            new()
            {
                Name = "John",
                Age = 30,
                Tags = ["a", "b"],
            },
            new()
            {
                Name = "Jane",
                Age = 25,
                Tags = [],
            },
        }.ToArray();

        var vm = CreateAndRunVirtualMachine(query, source);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["John", "a"], ["John", "b"]);
    }

    #endregion
}
