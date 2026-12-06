using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class NamedWindowCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("select Count(*) over 1 from #system.dual() window 1 as ()", "1", "after OVER")]
    [DataRow("select Count(*) over 'w' from #system.dual() window w as ()", "'w'", "after OVER")]
    [DataRow("select Count(*) over from #system.dual()", "from", "after OVER")]
    [DataRow("select 1 from #system.dual() window 1 as ()", "1 as", "in the WINDOW clause")]
    public void WindowNameRequiresAnIdentifier(string query, string marker, string context)
    {
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        var diagnostic = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2001_UnexpectedToken, diagnostic.Code, diagnostic.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.Contains("Expected a window name", diagnostic.Message);
        Assert.Contains(context, diagnostic.Message);
        var length = marker == "1 as" ? 1 : marker.Length;
        Assert.AreEqual(new TextSpan(query.IndexOf(marker, StringComparison.Ordinal), length), diagnostic.Span);
    }

    [TestMethod]
    [DataRow("w")]
    [DataRow("[1]")]
    [DataRow("[from]")]
    public void WindowName_OrdinaryOrBracketQuotedIdentifierCompiles(string name)
    {
        var result = Compile($"select Count(*) over {name} from #system.dual() window {name} as ()");

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NamedWindowCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
