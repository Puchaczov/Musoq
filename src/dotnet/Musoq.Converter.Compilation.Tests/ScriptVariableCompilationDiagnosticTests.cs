using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class ScriptVariableCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("let et: int = 1; select 1 from #system.dual()", "et", 4)]
    [DataRow("let /* dead */ dead: int = 1; select 1 from #system.dual()", "dead", 15)]
    [DataRow("let /* data */ data = array { 1 }; select 1 from #system.dual()", "data", 15)]
    public void UnusedVariable_ReportsTheDeclaredNameToken(string query, string variable, int nameOffset)
    {
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(UnusedVariable_ReportsTheDeclaredNameToken),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
        var diagnostic = compilation.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5023_UnusedScriptVariable, diagnostic.Code, diagnostic.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.AreEqual($"Script variable '{variable}' is not transitively used", diagnostic.Message);
        Assert.AreEqual(new TextSpan(nameOffset, variable.Length), diagnostic.Span);
    }

    [TestMethod]
    public void ReferencedVariable_CompilesWithoutUnusedDeclarationWarning()
    {
        const string query = "let et: int = 1; select $et from #system.dual()";

        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ReferencedVariable_CompilesWithoutUnusedDeclarationWarning),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Warnings);
    }
}
