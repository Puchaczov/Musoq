using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Examples.DataSources.StructuredInputs;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class CteArgumentCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow(
        "with data as (select 1 as Val, 2 as Val from values { (X: 1) } v) select n.Value from #inputs.numbers(values: data) n",
        "exactly one output column"
    )]
    [DataRow(
        "with data as (select 'todo' as Id, 'other' as Id, 'TODO' as Pattern from values { (X: 1) } v) select m.PatternId from #inputs.match('TODO', patterns: data) m",
        "duplicate column 'Id'"
    )]
    public void AmbiguousCteOutput_ReportsTheReceivingContractAtTheArgument(string query, string reason)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(AmbiguousCteOutput_ReportsTheReceivingContractAtTheArgument),
            new StructuredInputsSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3088_NoMatchingCallableOverload, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains(reason, error.Message);
        Assert.AreEqual("data", error.Arguments["cte"]);
        Assert.AreEqual(new TextSpan(query.LastIndexOf("data", StringComparison.Ordinal), 4), error.Span);
    }

    [TestMethod]
    [DataRow(
        "with data as (select 1 as Val from values { (X: 1) } v) select n.Value from #inputs.numbers(values: data) n"
    )]
    [DataRow(
        "with data as (select 'todo' as Id, 'TODO' as Pattern from values { (X: 1) } v) select m.PatternId from #inputs.match('TODO', patterns: data) m"
    )]
    [DataRow("with data as (select 1 as Val, 2 as Val from values { (X: 1) } v) select * from data")]
    public void ValidCteOutput_Compiles(string query)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ValidCteOutput_Compiles),
            new StructuredInputsSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
    }
}
