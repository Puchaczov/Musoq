using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class PagingCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("", "take 1 + 1", "TAKE", "+")]
    [DataRow("param(n: int = 1) ", "skip $n + 1", "SKIP", "+")]
    [DataRow("param(n: int = 1) ", "take $n::int", "TAKE", "::")]
    public void PagingExpression_ReportsThePagingRuleAtItsFirstOperator(
        string declaration,
        string paging,
        string clause,
        string operation
    )
    {
        var query = declaration + "select Dummy from #system.dual() " + paging;
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(PagingExpression_ReportsThePagingRuleAtItsFirstOperator),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2038_InvalidSliceCount, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains(clause, error.Message);
        Assert.Contains("integer literal", error.Message);
        Assert.Contains("$name", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(operation, StringComparison.Ordinal), operation.Length), error.Span);
    }

    [TestMethod]
    [DataRow("select Dummy from #system.dual() take 2")]
    [DataRow("param(n: int = 1) select Dummy from #system.dual() skip 0 take $n")]
    [DataRow(
        "select Dummy from (select Dummy from #system.dual() take 1) q union all select Dummy from #system.dual()"
    )]
    public void ValidPagingOperand_Compiles(string query)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ValidPagingOperand_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
    }
}
