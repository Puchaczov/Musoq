using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    public void InSubqueryShouldCompareTheElementOfAnUnqualifiedString()
    {
        const string sql = "select 1 from values {(S:'ab')} o where S[0] in (select i.T[0] from values {(T:'a')} i)";
        AssertQueryRows(sql, [1]);
    }

    [TestMethod]
    [DataRow("select 1 from #A.Entities() o where o.Array[1] > any (select i.N from values {(N:0)} i)")]
    [DataRow("select 1 from #A.Entities() o where Array[1] > any (select i.N from values {(N:0)} i)")]
    [DataRow("select 1 from values {(D:1)} o where 1 >= all (select i.Array[1] from #A.Entities() i)")]
    public void QuantifiedFilterShouldCompareTheIndexedValueOnEitherSide(string sql)
    {
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource(new BasicEntity("Ada")));
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1]);
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow(" where i.S='Y'", true)]
    public void NotInShouldKeepTheNullSemanticsOfAMissingDictionaryKey(string innerFilter, bool includesRow)
    {
        var sql =
            $"select 1 from #A.Entities() o where Dictionary['Z'] not in (select i.S from values {{(S:'X')}} i{innerFilter})";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource(new BasicEntity("Ada")));
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            includesRow
                ?
                [
                    [1],
                ]
                : []
        );
    }
}
