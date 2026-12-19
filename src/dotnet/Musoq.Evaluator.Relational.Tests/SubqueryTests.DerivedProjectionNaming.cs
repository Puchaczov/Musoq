using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    [DataRow("select 1 as [O'Brien] from values {(I:1)} v")]
    [DataRow("select [O'Brien] from values {([O'Brien]:1)} v")]
    [DataRow("with q as (select 1 as [O'Brien] from values {(I:1)} v) select * from q")]
    public void ProjectionShouldPreserveApostrophesInColumnNames(string sql)
    {
        AssertDerivedProjectionNameAndValue(sql, "O'Brien", 1);
    }

    [TestMethod]
    [DataRow("select 'ab' from values {(I:1)} i")]
    [DataRow("select Trim('ab') from values {(I:1)} i")]
    [DataRow("select 'ab' as [Two 'quotes'] from values {(I:1)} i")]
    [DataRow("select 'ab' from values {(I:1)} i union all select 'cd' from values {(I:1)} j")]
    public void ProjectedMembershipShouldReadTheCompletedInnerColumn(string inner)
    {
        var sql = $"select 'ab' in ({inner}) from values {{(O:1),(O:1)}} o";
        AssertQueryRows(sql, [true], [true]);
    }

    [TestMethod]
    [TestProperty("CandidateId", "SPECSTRESS-2026-09-29-P1-0232")]
    public void DerivedUnaliasedProjectionKeepsUnqualifiedName()
    {
        const string query = "select d.Value from (select v.Value from values { (Value: 7) } v) d";
        AssertDerivedProjectionNameAndValue(query, "Value");
    }

    [TestMethod]
    public void DerivedUnaliasedProjectionWithExplicitOuterAlias_ShouldPreserveValue()
    {
        const string query = "select d.Value as Value from (select v.Value from values { (Value: 7) } v) d";
        AssertDerivedProjectionNameAndValue(query, "Value");
    }

    [TestMethod]
    [TestProperty("CandidateId", "SPECSTRESS-2026-09-29-P1-0188")]
    public void DerivedTableExposesProjectionName()
    {
        const string query = "select q.Exposed from (select p.Value as Exposed from values { (Value: 7) } p) q";
        AssertDerivedProjectionNameAndValue(query);
    }

    [TestMethod]
    public void DerivedTableExplicitOuterAlias_ShouldPreserveExportedColumnAndValue()
    {
        const string query =
            "select q.Exposed as Exposed from (select p.Value as Exposed from values { (Value: 7) } p) q";
        AssertDerivedProjectionNameAndValue(query);
    }

    private void AssertDerivedProjectionNameAndValue(string query, string outputName = "Exposed", int expectedValue = 7)
    {
        using var compiled = CreateAndRunVirtualMachine(query, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, (outputName, typeof(int)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { expectedValue });
    }
}
