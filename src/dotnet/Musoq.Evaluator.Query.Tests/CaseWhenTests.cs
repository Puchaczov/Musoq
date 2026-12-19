using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class CaseWhenTests : BasicEntityTestBase
{
    [TestMethod]
    public void BooleanCaseInsideAnIntegerCaseConditionShouldKeepItsOwnBranchType()
    {
        const string sql = """
            select v.K,case when case when v.K is null then true else false end then 1 else 0 end as X
            from values {(K:1),(K:1),(K:null)} v
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 0], [1, 0], [null, 1]);
    }

    [TestMethod]
    public void WhenWhenTrueCaseWhenTest()
    {
        var query = "select (case when 1 = 1 then 1 else 0 end) as Value from #A.entities()";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(1, table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenFalseCaseWhenTest()
    {
        var query = "select (case when 1 = 2 then 1 else 0 end) as Value from #A.entities()";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(0, table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenTrueOnEntityFieldCaseWhenWithElseTest()
    {
        var query = "select (case when e.City = 'WARSAW' then 1 else 0 end) as Value from #A.entities() e";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(1, table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenTrueOnEntityField_ShouldNotThrowException()
    {
        var query =
            "select (case when e.City <> 'WROCLAW' then 'TEST' else e.ThrowException() end) as Value from #A.entities() e";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("TEST", table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenTrueOnEntityFieldWithAndCondition_ShouldNotThrowException()
    {
        var query =
            "select (case when e.City <> 'WROCLAW' AND e.City <> 'KRAKOW' then 'TEST' else e.ThrowException() end) as Value from #A.entities() e";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("TEST", table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenTrueOnEntityFieldWithOrCondition_ShouldNotThrowException()
    {
        var query =
            "select (case when e.City = 'WROCLAW' OR e.City = 'KRAKOW' then 'TEST' else e.ThrowException() end) as Value from #A.entities() e";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("KRAKOW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("TEST", table[0].ReadValues()[0]);
    }

    [TestMethod]
    public void WhenWhenFalseOnEntityField_ShouldThrowException()
    {
        var query =
            "select (case when e.City = 'WROCLAW' then 'TEST' else e.ThrowException() end) as Value from #A.entities() e";

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("WARSAW", "POLAND", 500)] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);

        var exception = Assert.Throws<QueryExecutionException>(() =>
            _ = vm.RunTable(TestContext.CancellationToken).Count
        );

        Assert.IsNotNull(exception.Envelope);
        Assert.AreEqual(DiagnosticCode.MQ9002_InternalExecutionError, exception.Envelope.Code);
        Assert.IsInstanceOfType<MethodCallThrownException>(exception.InnerException);
    }
}
