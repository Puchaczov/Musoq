using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class ValuesFromTests
{
    private const string DistinctApplyQuery = """
        SELECT DISTINCT a.Val
        FROM VALUES {(Id:1)} p
        CROSS APPLY (
          SELECT b.K, b.Val
          FROM VALUES {(K:1,Val:10),(K:1,Val:10)} b
          WHERE b.K=p.Id
        ) a;
        """;

    [TestMethod]
    public void DistinctApply_ShouldDeduplicateMatchingRows()
    {
        using var compiled = CreateAndRunVirtualMachine(DistinctApplyQuery, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(result, [10]);
    }

    [TestMethod]
    public void DistinctApply_ShouldBuildProjectedHashPayload()
    {
        var inspection = InstanceCreator.CompileForInspection(
            DistinctApplyQuery,
            Guid.NewGuid().ToString(),
            new BasicSchemaProvider<BasicEntity>(EmptySources()),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("CreateHashPayload [a <- AHashPayload0(", inspection.ExecutionPlanText);
        Assert.Contains("new HashJoinBucket<AHashPayload0>(a)", inspection.GeneratedCSharpCode);
        Assert.Contains("matches.Add(a)", inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void DistinctApply_ShouldKeepDifferentValuesInSameBucketAndIgnoreUnmatchedKeys()
    {
        const string query = """
            SELECT DISTINCT a.Val
            FROM VALUES {(Id:1),(Id:2),(Id:3)} p
            CROSS APPLY (
              SELECT b.K, b.Val
              FROM VALUES {(K:1,Val:10),(K:1,Val:20),(K:1,Val:10),(K:2,Val:30),(K:4,Val:40)} b
              WHERE b.K=p.Id
            ) a
            """;
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(result, [10], [20], [30]);
    }

    [TestMethod]
    [DataRow(
        "SELECT DISTINCT b.Val FROM VALUES {(Id:1)} p INNER JOIN VALUES {(K:1,Val:10),(K:1,Val:10)} b ON b.K=p.Id"
    )]
    [DataRow(
        "WITH expanded AS (SELECT a.Val AS Val FROM VALUES {(Id:1)} p CROSS APPLY (SELECT b.K, b.Val FROM VALUES {(K:1,Val:10),(K:1,Val:10)} b WHERE b.K=p.Id) a) SELECT DISTINCT Val FROM expanded"
    )]
    public void DistinctApply_EquivalentQueries_ShouldReturnOneRow(string query)
    {
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(result, [10]);
    }
}
