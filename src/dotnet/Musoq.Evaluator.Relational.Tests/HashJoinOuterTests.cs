using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class HashJoinOuterTests : BasicEntityTestBase
{
    private CompiledQuery CreateAndRunVirtualMachine(
        string script,
        IDictionary<string, IEnumerable<BasicEntity>> sources,
        CompilationOptions options
    )
    {
        return InstanceCreator.CompileForExecution(
            script,
            Guid.NewGuid().ToString(),
            new BasicSchemaProvider<BasicEntity>(sources),
            LoggerResolver,
            options
        );
    }

    [TestMethod]
    public void LeftJoin_HashJoin()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "left join #B.entities() b on a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 10 }]
            },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count, "HashJoin Left Join failed");

        var rows = table.OrderBy(r => r.ReadValue(0)).ToList();
        Assert.AreEqual("A1", rows[0].ReadValue(0));
        Assert.AreEqual("B1", rows[0].ReadValue(1));

        Assert.AreEqual("A2", rows[1].ReadValue(0));
        Assert.IsNull(rows[1].ReadValue(1));
    }

    [TestMethod]
    public void RightJoin_HashJoin()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "right join #B.entities() b on a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 100 }] },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 100 }, new BasicEntity { Name = "B2", Population = 200 }]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count, "HashJoin Right Join failed");

        var rows = table.OrderBy(r => r.ReadValue(1)).ToList();
        Assert.AreEqual("A1", rows[0].ReadValue(0));
        Assert.AreEqual("B1", rows[0].ReadValue(1));

        Assert.IsNull(rows[1].ReadValue(0));
        Assert.AreEqual("B2", rows[1].ReadValue(1));
    }

    [TestMethod]
    public void LeftJoin_HashJoin_WithProjection()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name + '_X', \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "left join #B.entities() b on a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 10 }]
            },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count, "HashJoin Left Join failed");

        var rows = table.OrderBy(r => r.ReadValue(0)).ToList();
        Assert.AreEqual("A1_X", rows[0].ReadValue(0));
        Assert.AreEqual("B1", rows[0].ReadValue(1));

        Assert.AreEqual("A2_X", rows[1].ReadValue(0));
        Assert.IsNull(rows[1].ReadValue(1));
    }
}
