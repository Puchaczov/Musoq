using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Multi;
using Musoq.Evaluator.Tests.Schema.Multi.First;
using Musoq.Evaluator.Tests.Schema.Multi.Second;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class LargeDataJoinTests : MultiSchemaTestBase
{
    [TestMethod]
    public void InnerHashJoin_SmallDuplicateAndUnmatchedInputs_ShouldReturnExactPairs()
    {
        const string query =
            "select first.FirstItem, second.FirstItem from #schema.first() first inner join #schema.second() second on first.FirstItem = second.FirstItem";
        FirstEntity[] first =
        [
            new() { FirstItem = "b" },
            new() { FirstItem = "missing" },
            new() { FirstItem = "a" },
            new() { FirstItem = "a" },
        ];
        SecondEntity[] second = [new() { FirstItem = "a" }, new() { FirstItem = "b" }, new() { FirstItem = "a" }];

        using var compiled = CreateAndRunVirtualMachine(
            query,
            first,
            second,
            new CompilationOptions(useHashJoin: true)
        );
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("FirstItem", typeof(string)),
            ("FirstItem", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["b", "b"],
            ["a", "a"],
            ["a", "a"],
            ["a", "a"],
            ["a", "a"]
        );
    }

    [TestMethod]
    public void InnerJoin_LargeDataset_ShouldWorkCorrectly()
    {
        const int size = 10000;
        const string query =
            "select first.FirstItem, second.FirstItem from #schema.first() first inner join #schema.second() second on first.FirstItem = second.FirstItem";

        var first = Enumerable.Range(0, size).Select(i => new FirstEntity { FirstItem = i.ToString() }).ToArray();
        var second = Enumerable.Range(0, size).Select(i => new SecondEntity { FirstItem = i.ToString() }).ToArray();

        var vm = CreateAndRunVirtualMachine(query, first, second, new CompilationOptions(useHashJoin: true));

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(size, table.Count);
    }

    [TestMethod]
    public void LeftOuterJoin_LargeDataset_ShouldWorkCorrectly()
    {
        const int size = 10000;
        const string query =
            "select first.FirstItem, second.FirstItem from #schema.first() first left outer join #schema.second() second on first.FirstItem = second.FirstItem";

        var first = Enumerable.Range(0, size).Select(i => new FirstEntity { FirstItem = i.ToString() }).ToArray();
        var second = Enumerable
            .Range(size / 2, size)
            .Select(i => new SecondEntity { FirstItem = i.ToString() })
            .ToArray();

        var vm = CreateAndRunVirtualMachine(query, first, second, new CompilationOptions(useHashJoin: true));

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(size, table.Count);

        var matchedRow = table.Single(r => (string)r.ReadValue(0) == (size - 1).ToString());
        Assert.AreEqual((size - 1).ToString(), matchedRow.ReadValue(1));

        var unmatchedRow = table.Single(r => (string)r.ReadValue(0) == "0");
        Assert.IsNull(unmatchedRow.ReadValue(1));
    }

    [TestMethod]
    public void RightOuterJoin_LargeDataset_ShouldWorkCorrectly()
    {
        const int size = 10000;
        const string query =
            "select first.FirstItem, second.FirstItem from #schema.first() first right outer join #schema.second() second on first.FirstItem = second.FirstItem";

        var first = Enumerable.Range(0, size).Select(i => new FirstEntity { FirstItem = i.ToString() }).ToArray();
        var second = Enumerable
            .Range(size / 2, size)
            .Select(i => new SecondEntity { FirstItem = i.ToString() })
            .ToArray();

        var vm = CreateAndRunVirtualMachine(query, first, second, new CompilationOptions(useHashJoin: true));

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(size, table.Count);

        var matchedRow = table.Single(r => (string)r.ReadValue(1) == (size / 2).ToString());
        Assert.AreEqual((size / 2).ToString(), matchedRow.ReadValue(0));

        var unmatchedRow = table.Single(r => (string)r.ReadValue(1) == (size + size / 2 - 1).ToString());
        Assert.IsNull(unmatchedRow.ReadValue(0));
    }

    protected CompiledQuery CreateAndRunVirtualMachine(
        string script,
        FirstEntity[] first,
        SecondEntity[] second,
        CompilationOptions options
    )
    {
        var schema = new MultiSchema(
            new Dictionary<string, (ISchemaTable SchemaTable, object RowSource)>
            {
                { "first", (new FirstEntityTable(), new MultiRowSource<FirstEntity>(first)) },
                { "second", (new SecondEntityTable(), new MultiRowSource<SecondEntity>(second)) },
            }
        );

        return InstanceCreator.CompileForExecution(
            script,
            Guid.NewGuid().ToString(),
            new MultiSchemaProvider(new Dictionary<string, ISchema> { { "#schema", schema } }),
            LoggerResolver,
            options
        );
    }
}
