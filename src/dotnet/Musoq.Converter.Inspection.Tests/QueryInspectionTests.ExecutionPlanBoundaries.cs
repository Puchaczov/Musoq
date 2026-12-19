using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Converter.Tests;

public partial class QueryInspectionTests
{
    [TestMethod]
    public void CompileForInspection_WhenQueryIsValid_ShouldReturnExecutionPlanText()
    {
        var result = CreateInspection();

        AssertTextEquals(
            string.Join(
                "\n",
                "ExecutionPlan [compiled]",
                "  Shapes",
                "    SourceEntity [d: DualEntity]",
                "      Dummy: string <- property Dummy",
                "    Generated [ResultRow0]",
                "      Dummy: string <- field Dummy",
                string.Empty,
                "  Body",
                "    PhaseBoundary [Begin]",
                "    PhaseBoundary [From]",
                "    SourceScan [d: DualEntity] -> dRows",
                "    BeginResult [result: ResultRow0 from ResultRow0]",
                "    PhaseBoundary [Select]",
                "    ChunkedForEach [d in dRows]",
                "      EmitRow [result <- ResultRow0(Dummy: d.Dummy)]",
                "    CompleteResult [result: ResultRow0 <- ResultRow0]"
            ),
            result.ExecutionPlanText
        );
    }
}
