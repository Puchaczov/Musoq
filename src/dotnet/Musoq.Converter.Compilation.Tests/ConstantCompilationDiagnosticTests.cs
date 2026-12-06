using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class ConstantCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("1 / 0", "1 / 0", DiagnosticCode.MQ3008_DivisionByZero, false)]
    [DataRow("1 / (2 - 2)", "1 / (2 - 2", DiagnosticCode.MQ3008_DivisionByZero, false)]
    [DataRow("2147483647 + 1", "2147483647 + 1", DiagnosticCode.MQ3032_ArithmeticOverflow, false)]
    [DataRow("1 / 0", "1 / 0", DiagnosticCode.MQ3008_DivisionByZero, true)]
    public void ConstantError_IsIndependentOfWhetherFoldingIsEnabled(
        string expression,
        string problem,
        DiagnosticCode code,
        bool guardedSubquery
    )
    {
        var query = guardedSubquery
            ? $"select case when o.Dummy = 'x' then (select {expression} from #system.dual() i where i.Dummy > o.Dummy) else 0 end from #system.dual() o"
            : $"select {expression} from #system.dual()";
        foreach (var useFolding in new[] { true, false })
        {
            var result = InstanceCreator.CompileWithDiagnostics(
                query,
                nameof(ConstantError_IsIndependentOfWhetherFoldingIsEnabled),
                new SystemSchemaProvider(),
                new TestsLoggerResolver(),
                new CompilationOptions(useConstantFolding: useFolding)
            );

            Assert.IsFalse(
                result.Succeeded,
                $"Folding enabled: {useFolding}. {string.Join(" | ", result.Diagnostics)}"
            );
            Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
            var error = result.Errors.Single();
            Assert.AreEqual(code, error.Code, $"Folding enabled: {useFolding}. {error.ToDetailedString()}");
            Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
            Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
            Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
            Assert.AreEqual(
                code == DiagnosticCode.MQ3008_DivisionByZero
                    ? "Division by zero in constant expression."
                    : "Arithmetic overflow in constant expression.",
                error.Message
            );
            Assert.AreEqual(
                new TextSpan(query.IndexOf(expression, StringComparison.Ordinal), problem.Length),
                error.Span
            );
        }
    }

    [TestMethod]
    [DataRow("1 / (2 - 1)")]
    [DataRow("2147483646 + 1")]
    public void ValidConstants_CompileWithFoldingDisabled(string expression)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"select {expression} from #system.dual()",
            nameof(ValidConstants_CompileWithFoldingDisabled),
            new SystemSchemaProvider(),
            new TestsLoggerResolver(),
            new CompilationOptions(useConstantFolding: false)
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }
}
