using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class PrecisionDiagnosticPropagationTests
{
    [TestMethod]
    public void InvalidConstantRegex_PropagatesThroughDiagnosticCompilation()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            "select Name from #data.entities() d where Name rlike '['",
            $"Precision_{Guid.NewGuid():N}",
            new EntitySetSchemaProvider(
                new Dictionary<string, IReadOnlyList<EntitySetEntity>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["#data"] = [new EntitySetEntity { Population = 42m }],
                }
            ),
            new TestsLoggerResolver()
        );

        var errors = result.Errors.ToArray();
        Assert.AreEqual(1, errors.Length, Describe(result.Diagnostics));
        Assert.AreEqual(DiagnosticCode.MQ3094_InvalidConstantRegex, errors[0].Code, Describe(result.Diagnostics));
        Assert.AreEqual(DiagnosticPhase.Bind, errors[0].Phase);
        Assert.IsNull(result.CompiledQuery);
    }

    [TestMethod]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike '\\[\b'")]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike '\x08\b'")]
    public void OrdinaryBackspaceOutsideCharacterClass_ReportsTheAuthoredWordBoundaryEscape(string query)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(OrdinaryBackspaceOutsideCharacterClass_ReportsTheAuthoredWordBoundaryEscape),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, Describe(result.Diagnostics));
        Assert.HasCount(1, result.Warnings, Describe(result.Diagnostics));
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5015_SuspiciousRegexEscape, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("regex", warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(@"\b", StringComparison.Ordinal), 2), warning.Span);
    }

    [TestMethod]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike '[\\]\b]'")]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike '[]\b]'")]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike 'x\u005b\b]'")]
    [DataRow(@"select Dummy from #system.dual() where Dummy rlike r'\[\b'")]
    public void IntentionalCharacterClassOrRawRegex_CompilesWithoutAnEscapeWarning(string query)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(IntentionalCharacterClassOrRawRegex_CompilesWithoutAnEscapeWarning),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, Describe(result.Diagnostics));
        Assert.IsEmpty(result.Warnings, Describe(result.Diagnostics));
    }

    private static string Describe(IReadOnlyList<Diagnostic> diagnostics) =>
        string.Join("\n", diagnostics.Select(diagnostic => $"[{diagnostic.Code}] {diagnostic.Message}"));
}
