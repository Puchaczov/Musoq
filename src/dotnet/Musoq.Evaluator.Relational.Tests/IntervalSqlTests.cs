using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class IntervalSqlTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("(ToDouble(1),ToDouble(4)) overlaps (ToDouble(2),ToDouble(3))", true)]
    [DataRow(
        "(ToDateTime('2020-01-01'),ToTimeSpan('01:00:00')) overlaps (ToDateTime('2020-01-01'),ToTimeSpan('00:10:00'))",
        true
    )]
    [DataRow("Interval(1,4) overlaps Interval(2,3)", true)]
    [DataRow("Interval(1,4) overlaps (4,6)", false)]
    [DataRow("(1,4) overlaps Interval(3,5)", true)]
    [DataRow("Duration(Interval(a.Id,6))", 5L)]
    [DataRow("IntervalStart(Interval(a.Id,6))", 1)]
    [DataRow("IntervalEnd(Interval(null,6))", null)]
    [DataRow("IntervalContains(Interval(1,4),4)", false)]
    [DataRow("IntervalContains(Interval(1,4),Interval(3,4))", true)]
    [DataRow("IsEmpty(Interval(2,2))", true)]
    [DataRow("Duration(Intersection(Interval(1,8),Interval(3,5)))", 2L)]
    [DataRow("Duration(Intersection(Interval(1,3),Interval(3,5)))", 0L)]
    [DataRow("Duration(Difference(Interval(1,8),Interval(3,5)))", 5L)]
    [DataRow("IntervalCount(Difference(Interval(1,8),Interval(3,5)))", 2)]
    [DataRow("IntervalCount(IntervalUnion(Interval(1,3),Interval(3,5)))", 1)]
    [DataRow("Duration(IntervalUnion(Interval(1,3),Interval(4,5)))", 3L)]
    [DataRow("Duration(SymmetricDifference(Interval(1,5),Interval(3,7)))", 4L)]
    [DataRow("Duration(Difference(Interval(0,100),IntervalUnion(Interval(10,30),Interval(40,70))))", 50L)]
    [DataRow("IntervalContains(Difference(Interval(1,8),Interval(3,5)),4)", false)]
    [DataRow("IntervalContains(Difference(Interval(1,8),Interval(3,5)),5)", true)]
    [DataRow("IsEmpty(Difference(Interval(1,2),Interval(0,3)))", true)]
    [DataRow("Duration(IntervalUnion(Interval(1,3),Interval(null,5)))", null)]
    [DataRow("(1,4) overlaps (2,3)", true)]
    [DataRow("(a.Id,a.Id+3) overlaps (3,4)", true)]
    [DataRow("(a.Id+1,a.Id) overlaps (null,4)", null)]
    [DataRow("(1L,4L) overlaps (2,3)", true)]
    [DataRow(
        "(ToDateTime('2020-01-01'),ToDateTime('2020-01-03')) overlaps (ToDateTime('2020-01-02'),ToDateTime('2020-01-03'))",
        true
    )]
    [DataRow("(1,2) overlaps (2,3)", false)]
    [DataRow("(1,4) overlaps (2,2)", false)]
    [DataRow("(1,3.5d) overlaps (3,4)", true)]
    [DataRow("(null,2) overlaps (1,3)", null)]
    [DataRow("OverlapStart(a.Id,5,2,4)", 2)]
    [DataRow("overlapend(1,5,2,4)", 4)]
    [DataRow("OverlapStart(1L,5,2,4)", 2L)]
    [DataRow("OverlapEnd(1,2,2,3)", null)]
    [DataRow("OverlapStart(1,4,2,2)", null)]
    [DataRow("OverlapStart(1,null,2,3)", null)]
    [DataRow("OverlapDuration(a.Id,6,3,4)", 1L)]
    [DataRow("OverlapDuration(1,2,2,5)", 0L)]
    [DataRow("OverlapDuration(1,2,4,5)", 0L)]
    [DataRow("OverlapDuration(1,5,2,2)", 0L)]
    [DataRow("OverlapDuration(1,null,2,5)", null)]
    public void Predicate_ShouldUseHalfOpenEndpoints(string expression, object? expected)
    {
        using var compiled = Compile(expression);
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { expected });
    }

    [TestMethod]
    [DataRow("(3,2) overlaps (1,4)", "MQ3123")]
    [DataRow("(1,2) overlaps (4,3)", "MQ3123")]
    [DataRow("(ToDouble(1),2) overlaps (1,4)", "MQ3007")]
    [DataRow("(1,'x') overlaps (1,4)", "MQ3007")]
    [DataRow("(null,null) overlaps (null,null)", "MQ3007")]
    [DataRow("OverlapEnd(2,1,2,3)", "MQ3123")]
    [DataRow("OverlapStart(1,2,3)", "MQ3087")]
    public void InvalidEndpoints_ShouldFailDuringBinding(string expression, string code)
    {
        var build = InstanceCreator.CompileWithDiagnostics(
            Query(expression),
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var compiled = build.CompiledQuery;
        Assert.IsFalse(build.Succeeded);
        var error = build.Errors.First();
        Assert.AreEqual(code, error.CodeString, error.Message);
        Assert.IsNotEmpty(error.SuggestedFixes);
        Assert.IsTrue(error.Span.Start >= 7);
        if (code == "MQ3123")
            Assert.AreEqual(1, error.RelatedLocations.Count);
    }

    [TestMethod]
    [DataRow("$lo", "4", "MQ3123")]
    [DataRow("$lo+1", "5", "MQ3123")]
    [DataRow("$lo::long", "4L", "MQ3123")]
    [DataRow("$lo+2147483647", "6", "MQ3032")]
    [DataRow("a.Id", "$lo+2147483647", "MQ3032")]
    [DataRow("$lo", "$lo", "MQ5011")]
    public void TypedConstants_ShouldValidateBeforeExecution(string start, string end, string code)
    {
        var sql = $"let lo:int=5; select ({start},{end}) overlaps (1,6) from values {{(Id:1)}} a";
        var build = InstanceCreator.CompileWithDiagnostics(
            sql,
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            new CompilationOptions(useConstantFolding: false)
        );
        using var compiled = build.CompiledQuery;
        Assert.IsTrue(build.Diagnostics.Any(d => d.CodeString == code), string.Join(" ", build.Diagnostics));
        if (code == "MQ5011")
        {
            using var table = compiled!.RunTable();
            TableMaterializationTestHelper.AssertRowsInOrder(table, new object?[] { false });
        }
        else
            Assert.IsFalse(build.Succeeded);
    }

    [TestMethod]
    [DataRow("(a.Id,5) overlaps (1,3)", 1)]
    [DataRow("(a.Id,5) overlaps (b.Id,3)", 0)]
    public void JoinWarning_ShouldIdentifyUnrestrictedSide(string predicate, int warnings)
    {
        var sql = $"select a.Id from values {{(Id:1)}} a inner join values {{(Id:2)}} b on {predicate}";
        var build = InstanceCreator.CompileWithDiagnostics(
            sql,
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var compiled = build.CompiledQuery;
        Assert.AreEqual(
            warnings,
            build.Diagnostics.Count(d => d.CodeString == "MQ5028"),
            string.Join(" ", build.Diagnostics)
        );
        using var result = compiled!.RunTable();
        Assert.AreEqual(1, result.Count);
    }

    [TestMethod]
    public void EvaluatedReversal_ShouldFailAtRuntime()
    {
        using var compiled = Compile("(a.Id+1,a.Id) overlaps (3,4)");
        var error = Assert.Throws<Exception>(() =>
        {
            using var result = compiled.RunTable();
            _ = result.Count;
        });
        var reversal = Assert.IsInstanceOfType<Musoq.Runtime.Exceptions.ReversedIntervalException>(
            error.GetBaseException()
        );
        Assert.IsNotNull(reversal.Span);
        Assert.AreEqual(7, reversal.Span.Value.Start);
        Assert.AreEqual("2", reversal.Start);
        Assert.AreEqual("1", reversal.End);
        var diagnostic = reversal.ToDiagnostic();
        Assert.AreEqual("first", diagnostic.Arguments["side"]);
        Assert.AreEqual("2", diagnostic.Arguments["start"]);
        Assert.AreEqual("1", diagnostic.Arguments["end"]);
        Assert.AreEqual(reversal.Span.Value, diagnostic.Span);
        Assert.IsNotEmpty(diagnostic.SuggestedFixes);
    }

    [TestMethod]
    [DataRow("(2,2) overlaps (1,3)", "MQ5011")]
    [DataRow("(1,2) overlaps (2,3)", "MQ5011")]
    [DataRow("(a.Id,a.Id) overlaps (1,3)", "MQ5011")]
    [DataRow("(1,2) overlaps (null,3)", "MQ5017")]
    [DataRow("(a.Id,a.Id+1) overlaps (2,3)", null)]
    [DataRow("(1,3) overlaps (2,4)", null)]
    public void Advisory_ShouldOnlyWarnOnProvenCases(string expression, string? code)
    {
        var build = InstanceCreator.CompileWithDiagnostics(
            Query(expression),
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var compiled = build.CompiledQuery;
        Assert.IsTrue(build.Succeeded);
        var warnings = build.Warnings.Where(w => w.CodeString is "MQ5011" or "MQ5017").ToArray();
        if (code == null)
        {
            Assert.IsEmpty(warnings);
            return;
        }
        var warning = warnings.Single();
        Assert.AreEqual(code, warning.CodeString);
        Assert.IsNotEmpty(warning.SuggestedFixes);
        Assert.AreEqual(7, warning.Span.Start);
    }

    [TestMethod]
    public void Duration_ShouldWidenBeforeSubtraction()
    {
        using var compiled = Compile(
            "OverlapDuration(-2147483647,2147483647,-2147483647,2147483647),OverlapDuration(1L,5L,2L,4L),OverlapDuration(1,4.5d,2,6)"
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { 4294967294L, 2m, 2.5m });
    }

    [TestMethod]
    public void Duration_ShouldUseElapsedTime()
    {
        using var compiled = Compile(
            "OverlapDuration(ToDateTime('2020-01-01'),ToDateTime('2020-01-04'),ToDateTime('2020-01-02'),ToDateTime('2020-01-03'))"
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { TimeSpan.FromDays(1) });
    }

    [TestMethod]
    public void Duration_ShouldRejectUnrepresentableElapsedTime()
    {
        var error = Assert.Throws<OverflowException>(() =>
            Musoq.Runtime.Helpers.IntervalOperations.OverlapDuration(
                TimeSpan.MinValue,
                TimeSpan.MaxValue,
                TimeSpan.MinValue,
                TimeSpan.MaxValue
            )
        );
        Assert.AreEqual(
            "MQ7018",
            Musoq.Runtime.Exceptions.RuntimeExpressionFailureDiagnostic.Create(error)?.CodeString
        );
    }

    private static string Query(string expression) => $"select {expression} as Found from values {{ (Id:1) }} a";

    private CompiledQuery Compile(string expression) =>
        InstanceCreator.CompileForExecution(
            Query(expression),
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
}
