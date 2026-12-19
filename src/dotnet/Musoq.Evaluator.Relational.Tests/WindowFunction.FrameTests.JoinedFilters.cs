using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class WindowFunctionFrameTests
{
    [TestMethod]
    [DataRow("s.F is null", 14)]
    [DataRow("s.F is not null", 28)]
    [DataRow("s.F=true", 10)]
    public void JoinedWindowFilterShouldRetainColumnsUsedOnlyByTheFilter(string predicate, int sum)
    {
        var sql =
            "select s.I,Sum(s.N) filter (where "
            + predicate
            + ") over() as S "
            + "from values {(I:1,N:5,F:true),(I:2,N:7,F:null),(I:3,N:9,F:false)} s "
            + "cross join values {(Z:1),(Z:2)} z";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [1, sum],
            [1, sum],
            [2, sum],
            [2, sum],
            [3, sum],
            [3, sum]
        );
    }
}
