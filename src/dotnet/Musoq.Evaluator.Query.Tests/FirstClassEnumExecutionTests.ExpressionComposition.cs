using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public sealed partial class FirstClassEnumExecutionTests
{
    [TestMethod]
    [DataRow("e.OptionalStatus ?? e.Status")]
    [DataRow("case when e.OptionalStatus is null then e.Status else e.OptionalStatus end")]
    public void NullFallbackShouldKeepTheEnumIdentity(string expression)
    {
        var sql = $"with q as (select {expression} as S from #schema.first() e) select EnumName(q.S) from q";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Running"], ["Queued"], ["Queued"], [null]);
    }

    [TestMethod]
    public void NullFallbackShouldBindAQuotedAliasToItsEnumMember()
    {
        const string sql = "select EnumName(e.OptionalStatus ?? 'Active') from #schema.first() e";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Running"], ["Queued"], ["Queued"], ["Running"]);
    }

    [TestMethod]
    public void GroupedEnumIntrinsicsShouldKeepTheirDescriptorDuringFinalization()
    {
        const string sql =
            "select EnumName(e.Status),IsDefined(e.Status),Count(*) from #schema.first() e group by e.Status";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Running", true, 3L], [null, false, 1L]);
    }

    [TestMethod]
    public void CorrelatedScalarProjectionShouldRetainTheCapturedEnumIdentity()
    {
        const string sql = "select EnumName((select e.Status from values {(I:1)} v)) from #schema.first() e";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Running"], ["Running"], ["Running"], [null]);
    }

    [TestMethod]
    [DataRow("where e.Status='Finished'", false)]
    [DataRow("where not IsDefined(e.Status)", true)]
    public void ScalarSubqueryWithAProjectedEnumShouldReturnItsNullableEnumValue(string filter, bool hasRow)
    {
        var sql = "select EnumValue((select e.Status from #schema.first() e " + filter + ")) from values {(I:1)} v";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [hasRow ? (short?)99 : null]);
    }

    [TestMethod]
    public void MissingOuterEnumShouldProduceNullNameAndFalsePredicates()
    {
        const string sql =
            "select v.K,EnumName(e.Status),IsDefined(e.Status),HasAnyFlags(e.Access,'Read'),"
            + "HasAllFlags(e.Access,'Read') from values {(K:20),(K:30)} v left join #schema.first() e "
            + "on v.K=EnumValue(e.Status)";
        using var compiled = CreateAndRunVirtualMachine(sql, EnumCompositionRows());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [20, "Running", true, false, false],
            [20, "Running", true, false, false],
            [20, "Running", true, false, false],
            [30, null, false, false, false]
        );
    }

    [TestMethod]
    public void EqualityCorrelatedScalarEnumShouldKeepItsIdentityAcrossTheCardinalityCheck()
    {
        const string sql =
            "select o.K,EnumName((select i.Status from #schema.first() i where i.Id=o.K)) "
            + "from values {(K:1),(K:3),(K:4),(K:8)} o";
        KeyedEnumRow[] rows =
        [
            new(1, NativeJobStatus.Queued),
            new(2, NativeJobStatus.Running),
            new(2, NativeJobStatus.Running),
            new(3, (NativeJobStatus)99),
            new(4, NativeJobStatus.Finished),
        ];
        using var compiled = CreateAndRunVirtualMachine(sql, rows);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [1, "Queued"],
            [3, null],
            [4, "Finished"],
            [8, null]
        );
    }

    public sealed record KeyedEnumRow(int Id, NativeJobStatus Status);

    private static EnumExecutionEntity[] EnumCompositionRows() =>
        [
            new(NativeJobStatus.Running, NativeFileAccess.None, null, null),
            new(NativeJobStatus.Running, NativeFileAccess.None, NativeJobStatus.Queued, null),
            new(NativeJobStatus.Running, NativeFileAccess.None, NativeJobStatus.Queued, null),
            new((NativeJobStatus)99, NativeFileAccess.None, null, null),
        ];
}
