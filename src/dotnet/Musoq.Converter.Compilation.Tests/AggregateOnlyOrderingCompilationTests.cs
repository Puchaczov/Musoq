using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class AggregateOnlyOrderingCompilationTests
{
    private const string Source = " from values { (N: 1), (N: 2) } a";
    private const string CountRows = "select Count(*)" + Source;
    private const string LiteralOrder = " order by 'constant'";

    [TestMethod]
    [DataRow(CountRows + LiteralOrder + " take 1", "Count(*)")]
    [DataRow(CountRows + LiteralOrder + " desc", "Count(*)")]
    [DataRow(CountRows + LiteralOrder + " desc nulls first skip 1 take 1", "Count(*)")]
    [DataRow(CountRows + LiteralOrder + " take 0", "Count(*)")]
    [DataRow("param (n: int = 1); " + CountRows + LiteralOrder + " take $n", "Count(*)")]
    [DataRow(CountRows + " group by 'one' having Count(*) > 0" + LiteralOrder + " take 2", "Count(*)")]
    [DataRow("select Count(*) as total" + Source + " order by total desc take 1", "total")]
    [DataRow(CountRows + " take 1", "Count(*)")]
    public void AggregateOnlyOrdering_CompilesWithoutExposingSortKeys(string query, string outputName)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(AggregateOnlyOrdering_CompilesWithoutExposingSortKeys),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
        using var compiled = result.CompiledQuery;

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics.Select(item => item.ToDetailedString())));
        Assert.IsEmpty(result.Diagnostics);

        var finalResult = result.BuildItems?.ExecutionPlan?.FinalResult;
        Assert.IsNotNull(finalResult);
        Assert.HasCount(1, finalResult.Shape.Fields);
        Assert.AreEqual(outputName, finalResult.Shape.Fields[0].Name);
        Assert.HasCount(1, finalResult.ColumnMetadata.Fields);
        Assert.AreEqual(outputName, finalResult.ColumnMetadata.Fields[0].Name);
    }
}
