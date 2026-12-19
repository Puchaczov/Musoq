using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class ValuesFromTests
{
    [TestMethod]
    [DataRow("APPLY", "K", 10, 20, "", 20)]
    [DataRow("APPLY", "K", 20, 10, "ASC", 20)]
    [DataRow("JOIN", "K", 10, 20, "ASC", 20)]
    [DataRow("APPLY", "LeftKey", 10, 20, "ASC", 20)]
    [DataRow("JOIN", "LeftKey", 20, 10, "DESC", 10)]
    public void DistinctHiddenOrdering_ShouldPreserveQualifiedInputs(
        string operation,
        string leftKey,
        int first,
        int second,
        string direction,
        int expected
    )
    {
        var query = $$"""
            SELECT DISTINCT r.K AS Val
            FROM VALUES {({{leftKey}}:1)} l
            CROSS {{operation}} VALUES {(K:{{first}}),(K:{{second}})} r
            ORDER BY l.{{leftKey}} - r.K {{direction}}
            TAKE 1;
            """;
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Val", typeof(int)));
        TableMaterializationTestHelper.AssertRowsInOrder(result, [expected]);
    }

    [TestMethod]
    public void DistinctHiddenOrdering_ShouldExcludeSortKeyFromDistinctKey()
    {
        const string query = """
            SELECT DISTINCT r.K AS Val
            FROM VALUES {(K:1),(K:2)} l
            CROSS APPLY VALUES {(K:10),(K:20),(K:10)} r
            ORDER BY l.K - r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Val", typeof(int)));
        TableMaterializationTestHelper.AssertRowsInOrder(result, [20], [10]);
    }

    [TestMethod]
    [DataRow("SELECT r.K AS Val FROM VALUES {(K:1)} l CROSS APPLY VALUES {(K:10),(K:20)} r ORDER BY l.K - r.K TAKE 1")]
    [DataRow(
        "WITH s AS (SELECT DISTINCT r.K AS Val, l.K - r.K AS SortKey FROM VALUES {(K:1)} l CROSS APPLY VALUES {(K:10),(K:20)} r) SELECT Val FROM s ORDER BY SortKey TAKE 1"
    )]
    public void DistinctHiddenOrdering_Controls_ShouldReturnLargestRightKey(string query)
    {
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(result, [20]);
    }

    [TestMethod]
    [DataRow("r.K AS Val")]
    [DataRow("r.K")]
    public void DistinctHiddenOrdering_ShouldNotResolveQualifiedKeyByLeafName(string projection)
    {
        var query = $$"""
            SELECT DISTINCT {{projection}}
            FROM VALUES {(K:2,Id:10),(K:1,Id:20)} l
            INNER JOIN VALUES {(K:10),(K:20)} r ON l.Id = r.K
            ORDER BY l.K
            """;
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(result, [20], [10]);
    }
}
