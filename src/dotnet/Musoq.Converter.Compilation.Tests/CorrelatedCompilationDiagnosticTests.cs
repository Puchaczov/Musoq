using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class CorrelatedCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("1 / 0", DiagnosticCode.MQ3008_DivisionByZero, "Division by zero in constant expression.", false)]
    [DataRow(
        "2147483647 + 1",
        DiagnosticCode.MQ3032_ArithmeticOverflow,
        "Arithmetic overflow in constant expression.",
        false
    )]
    [DataRow("1 / 0", DiagnosticCode.MQ3008_DivisionByZero, "Division by zero in constant expression.", true)]
    [DataRow(
        "2147483647 + 1",
        DiagnosticCode.MQ3032_ArithmeticOverflow,
        "Arithmetic overflow in constant expression.",
        true
    )]
    public void InvalidConstantInCorrelatedSubquery_ReportsItsOwnSourceSpan(
        string expression,
        DiagnosticCode code,
        string message,
        bool guarded
    )
    {
        var query = CreateQuery(expression, guarded);

        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(InvalidConstantInCorrelatedSubquery_ReportsItsOwnSourceSpan),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded, string.Join(" | ", result.Diagnostics));
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(code, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.AreEqual(message, error.Message);
        Assert.AreEqual(
            new TextSpan(query.IndexOf(expression, StringComparison.Ordinal), expression.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow("1 / 1", false)]
    [DataRow("2147483646 + 1", false)]
    [DataRow("1 / 1", true)]
    [DataRow("2147483646 + 1", true)]
    public void ValidConstantInCorrelatedSubquery_Compiles(string expression, bool guarded)
    {
        var query = CreateQuery(expression, guarded);

        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ValidConstantInCorrelatedSubquery_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
    }

    private static string CreateQuery(string expression, bool guarded)
    {
        var subquery = $"(select {expression} from #system.dual() i where i.Dummy > o.Dummy)";
        var projection = guarded ? $"case when o.Dummy = 'x' then {subquery} else 0 end" : subquery;
        return $"select {projection} from #system.dual() o";
    }
}
