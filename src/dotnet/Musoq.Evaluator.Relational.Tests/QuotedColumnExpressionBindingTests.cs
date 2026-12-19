using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class QuotedColumnExpressionBindingTests : BasicEntityTestBase
{
    private const string Source = " from values {(Id:1,X:null,[X IS NULL]:false),(Id:2,X:8,[X IS NULL]:true)} v";

    [TestMethod]
    public void WindowRankingsShouldDistinguishAQuotedColumnFromANullTest()
    {
        const string sql =
            "select v.Id,RowNumber() over (order by v.[X IS NULL]) as A,"
            + "RowNumber() over (order by v.X is null) as B"
            + Source;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 1L, 2L], [2, 2L, 1L]);
    }

    [TestMethod]
    public void WindowFiltersShouldDistinguishAQuotedColumnFromANullTest()
    {
        const string frame = " over (order by v.Id rows between unbounded preceding and current row)";
        const string sql =
            "select v.Id,Count(*) filter (where v.[X IS NULL])"
            + frame
            + " as A,Count(*) filter (where v.X is null)"
            + frame
            + " as B"
            + Source;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 0L, 1L], [2, 1L, 1L]);
    }

    [TestMethod]
    public void OrderByNullTestShouldUseItsOwnValueWhenAQuotedColumnHasTheSameText()
    {
        const string sql = "select v.Id,v.[X IS NULL] as A" + Source + " order by v.X is null";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsInOrder(table, [2, true], [1, false]);
    }
}
