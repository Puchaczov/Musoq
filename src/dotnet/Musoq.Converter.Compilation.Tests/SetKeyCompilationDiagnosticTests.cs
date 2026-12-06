using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class SetKeyCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("union")]
    [DataRow("except")]
    [DataRow("intersect")]
    public void ExplicitSetKey_RejectsAnAmbiguousLeftProjection(string operation)
    {
        var query =
            $"select 1 as K, 2 as K from #system.dual() {operation} (K) select 1 as A, 3 as B from #system.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ExplicitSetKey_RejectsAnAmbiguousLeftProjection),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded, string.Join(" | ", result.Diagnostics));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3002_AmbiguousColumn, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("key 'K'", error.Message);
        Assert.Contains("left projection", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("(K)", StringComparison.Ordinal) + 1, 1), error.Span);
    }

    [TestMethod]
    [DataRow("select 1 as K, 2 as K from #system.dual() union select 1 as A, 3 as B from #system.dual()")]
    [DataRow("select 1 as K, 2 as V from #system.dual() union (K) select 1 as A, 3 as B from #system.dual()")]
    public void SetKey_UnambiguousOrImplicitProjection_Compiles(string query)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(SetKey_UnambiguousOrImplicitProjection_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
    }
}
