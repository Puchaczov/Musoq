using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class StarModifierCompilationDiagnosticTests
{
    private const string SingleSource = " from values { (Name: 'Ada', City: 'Warsaw') } a";
    private const string JoinedSources = " from values { (Name: 'Ada') } a cross join values { (Name: 'Bea') } b";

    [TestMethod]
    [DataRow("like", "'Z%'")]
    [DataRow("not like", "'%'")]
    public void StarPatternSelectingNoColumns_PointsAtItsLiteral(string modifier, string pattern)
    {
        var projection = $"select * {modifier} {pattern}";
        var error = AssertCompileError(
            Compile(projection + SingleSource),
            DiagnosticCode.MQ3045_StarLikeMatchedNoColumns
        );

        Assert.Contains(modifier, error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("matched no columns", error.Message);
        Assert.AreEqual(new TextSpan(projection.Length - pattern.Length, pattern.Length), error.Span);
    }

    [TestMethod]
    [DataRow("Name", "a.Name")]
    [DataRow("a.Name", "Name")]
    public void RepeatedRenameSource_RejectsBothSpellingsOfTheSameColumn(string first, string repeated)
    {
        var prefix = $"select a.* rename ({first} as X, ";
        var error = AssertCompileError(
            Compile($"{prefix}{repeated} as Y){SingleSource}"),
            DiagnosticCode.MQ3068_StarRenameDuplicateSource
        );

        Assert.Contains($"Duplicate source column '{repeated}'", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, repeated.Length), error.Span);
    }

    [TestMethod]
    public void AmbiguousRenameSource_RequestsQualification()
    {
        const string prefix = "select * rename (";
        var error = AssertCompileError(
            Compile($"{prefix}Name as X){JoinedSources}"),
            DiagnosticCode.MQ3002_AmbiguousColumn
        );

        Assert.Contains("'Name'", error.Message);
        Assert.Contains("qualify", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(new TextSpan(prefix.Length, "Name".Length), error.Span);
    }

    [TestMethod]
    public void MissingRenameSource_PointsAtTheMissingName()
    {
        const string prefix = "select * rename (";
        var error = AssertCompileError(
            Compile($"{prefix}Missing as X){JoinedSources}"),
            DiagnosticCode.MQ3070_StarRenameColumnNotFound
        );

        Assert.Contains("non-existent output column 'Missing'", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, "Missing".Length), error.Span);
    }

    [TestMethod]
    [DataRow("select * like 'N%'" + SingleSource)]
    [DataRow("select * not like 'Z%'" + SingleSource)]
    [DataRow("select a.* rename (Name as X, a.City as Y)" + SingleSource)]
    [DataRow("select * rename (a.Name as X)" + JoinedSources)]
    public void ValidStarModifiers_Compile(string query)
    {
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static Diagnostic AssertCompileError(BuildResult result, DiagnosticCode code)
    {
        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(code, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        return error;
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(StarModifierCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
