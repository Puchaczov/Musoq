using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class HashOptionalSchemaComprehensiveTests
{
    [TestMethod]
    public void HashOptional_SelectAllColumns_ShouldWork()
    {
        var query = "select * from A.Entities()";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "Test1",
                        City = "City1",
                        Population = 100,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.IsGreaterThan(0, table.Columns.Count());
        Assert.AreEqual(1, table.Count);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("Population", typeof(decimal)),
            ("Money", typeof(decimal)),
            ("Month", typeof(string)),
            ("Time", typeof(System.DateTime)),
            ("Id", typeof(int)),
            ("NullableValue", typeof(int?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["Test1", "City1", null, 100m, 0m, "", default(System.DateTime), 0, null]
        );
    }

    [TestMethod]
    public void HashOptional_DescSchema_ShouldWork()
    {
        var query = "desc A";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Columns.Count());
        Assert.IsGreaterThan(0, table.Count, "Should return at least one method");
        Assert.IsTrue(table.Any(row => (string)row.ReadValue(0) == "entities"), "Should contain 'entities' method");
    }

    [TestMethod]
    public void HashOptional_DescSchemaMethod_ShouldWork()
    {
        var query = "desc A.entities";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Columns.Count());
        Assert.AreEqual(1, table.Count, "Should return exactly one method name");
        Assert.AreEqual("entities", table[0].ReadValue(0), "Should return the method name");
    }

    [TestMethod]
    public void HashOptional_DescSchemaMethodWithParentheses_ShouldWork()
    {
        var query = "desc A.entities()";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(3, table.Columns.Count(), "Should have 3 columns: Name, Index, Type");
        Assert.IsGreaterThan(0, table.Count, "Should return at least one column");
        Assert.IsTrue(table.Any(row => (string)row.ReadValue(0) == "Name"), "Should contain 'Name' column");
    }

    [TestMethod]
    public void HashOptional_DescFunctionsSchema_ShouldWork()
    {
        var query = "desc functions A";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(4, table.Columns.Count(), "Should have 4 columns: Method, Description, Category, and Source");
        Assert.IsGreaterThan(0, table.Count, "Should return at least one method");
    }

    [TestMethod]
    public void HashOptional_DescFunctionsSchemaMethod_ShouldWork()
    {
        var query = "desc functions A.entities";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(4, table.Columns.Count(), "Should have 4 columns: Method, Description, Category, and Source");
        Assert.IsGreaterThan(0, table.Count, "Should return at least one library method");
    }

    [TestMethod]
    public void HashOptional_DescFunctionsSchemaMethodWithParentheses_ShouldWork()
    {
        var query = "desc functions A.entities()";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", [new BasicEntity("test")] } };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(4, table.Columns.Count(), "Should have 4 columns: Method, Description, Category, and Source");
        Assert.IsGreaterThan(0, table.Count, "Should return at least one method");
    }
}
