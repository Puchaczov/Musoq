using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class IndexCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("'bad'", "string", "")]
    [DataRow("1L", "long", "")]
    [DataRow("$ix", "int?", "param(ix: int? = null) ")]
    public void IndexWithWrongType_IdentifiesTheArgument(string index, string actualType, string declarations)
    {
        var result = CompileCollectionIndex(index, out var query, declarations);

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3005_TypeMismatch, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("index", error.Message);
        Assert.Contains("requires int", error.Message);
        Assert.Contains($"received {actualType}", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(index, StringComparison.Ordinal), index.Length), error.Span);
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("-1")]
    public void ValidCollectionIndex_Compiles(string index)
    {
        var result = CompileCollectionIndex(index, out _);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    public void IndexOnScalar_RetainsTheMissingIndexerError()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            "let num: int = 7; select $num[0] from #system.dual()",
            nameof(IndexOnScalar_RetainsTheMissingIndexerError),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(DiagnosticCode.MQ3018_NoIndexer, result.Errors.Single().Code);
    }

    [TestMethod]
    public void UnknownIndexIdentifier_ReportsOnlyTheUnknownColumn()
    {
        const string index = "Missing";
        var result = CompileCollectionIndex(index, out var query);

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3001_UnknownColumn, error.Code);
        Assert.Contains(index, error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(index, StringComparison.Ordinal), index.Length), error.Span);
    }

    private static BuildResult CompileCollectionIndex(string index, out string query, string declarations = "")
    {
        query = $"{declarations}let nums: int[] = array {{ 7 }}; select $nums[{index}] from #system.dual()";
        return InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(IndexCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
    }
}
