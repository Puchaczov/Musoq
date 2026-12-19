using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

public partial class GroupByTests
{
    [TestMethod]
    [DataRow("o.K", "o.K as KeyValue")]
    [DataRow("all", "o.K as KeyValue")]
    [DataRow("1", "o.K as KeyValue")]
    [DataRow("KeyValue", "o.K as KeyValue")]
    [DataRow("all", "o.*")]
    [DataRow("1", "o.*")]
    public void HavingExistsShouldUseTheBoundGroupKey(string grouping, string projection)
    {
        var sql =
            $"select {projection},Count(*) from values {{(K:1),(K:1),(K:2),(K:null)}} o group by {grouping} "
            + "having exists (select 1 from values {(J:1),(J:1)} i where i.J=o.K)";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L]);
    }

    [TestMethod]
    [DataRow("case when Count(*)=1 then false else true end")]
    [DataRow("case when Count(*)=1 then false else exists (select 1 from values {(J:1)} i where i.J=o.K) end")]
    [DataRow("case when Count(*)>1 then 1 when o.K=2 then 2 else null end=1")]
    public void HavingCaseShouldEvaluateTheSelectedGroupBranch(string predicate)
    {
        var sql = "select o.K,Count(*) from values {(K:1),(K:1),(K:2),(K:null)} o group by o.K having " + predicate;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L]);
    }

    [TestMethod]
    [DataRow("1 in (select 1 from values {(I:1)} i)", true)]
    [DataRow("1 not in (select 2 from values {(I:1)} i)", true)]
    [DataRow("1 in (select 1 from values {(I:1)} i where i.I=0)", false)]
    public void HavingLiteralMembershipShouldFilterAllGroupsTogether(string predicate, bool present)
    {
        var sql = "select o.K,Count(*) from values {(K:1),(K:1),(K:null)} o group by o.K having " + predicate;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        if (present)
            TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L], [null, 1L]);
        else
            Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    [DataRow("K")]
    [DataRow("GroupedK")]
    public void HavingMembershipShouldResolveTheUnqualifiedGroupOperand(string operand)
    {
        var sql =
            "select o.K as GroupedK,Count(*) from values {(K:1),(K:1),(K:null)} o group by o.K having "
            + operand
            + " in (select 1 from values {(I:1)} i)";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L]);
    }

    [TestMethod]
    [DataRow("all")]
    [DataRow("1")]
    [DataRow("GroupedK")]
    public void HavingExistsShouldRejectANonGroupedCaptureAfterProjectionBinding(string grouping)
    {
        var sql =
            "select o.K as GroupedK, Count(*) from values {(K:1,V:2),(K:1,V:3)} o group by "
            + grouping
            + " having exists (select 1 from values {(J:3)} i where i.J=o.V)";
        var exception = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(sql, CreateSingleSource()));
        Assert.AreEqual(DiagnosticCode.MQ2024_InvalidSubquery, exception.PrimaryEnvelope.Code);
    }

    [TestMethod]
    public void HavingCoalesceShouldUseTheFallbackOnlyForTheNullGroupKey()
    {
        const string sql =
            "select o.K,Count(*) from values {(K:1),(K:1),(K:2),(K:null)} o group by o.K having (o.K ?? 1)=1";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L], [null, 1L]);
    }
}
