using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class QualifyTests
{
    [TestMethod]
    public void StrictFractionalRowNumberBoundShouldIncludeTheFirstRow()
    {
        AssertQueryRows("select RowNumber() over (order by N) as R from values {(N:1)} v qualify R < 1.4", [1L]);
    }

    [TestMethod]
    public void ReversedFractionalDenseRankBoundShouldIncludeEveryQualifyingPeer()
    {
        const string sql = """
            select N, DenseRank() over (order by N) as R
            from values {(N:1),(N:1),(N:null),(N:3)} v qualify 2.4 > R
            """;
        AssertQueryRows(sql, [null, 1L], [1, 2L], [1, 2L]);
    }
}
