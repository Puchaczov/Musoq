using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class RowNumberDuplicateLabelTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("", 1, 2)]
    [DataRow(" skip 1 take 1", 2)]
    public void SortingShouldRenumberOnlyTheOrdinalProjection(string slice, params int[] positions)
    {
        var sql = "select 8 as R,RowNumber() as R from values {(K:2),(K:1)} v order by K" + slice;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(
            result,
            System.Array.ConvertAll(positions, position => new object?[] { 8, position })
        );
    }

    [TestMethod]
    public void SortingShouldPreserveANullableValueFollowingAnOrdinalWithTheSameLabel()
    {
        const string sql = "select RowNumber() as A,N as A from values {(K:2,N:7),(K:1,N:null)} v order by K";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(result, [1, null], [2, 7]);
    }
}
