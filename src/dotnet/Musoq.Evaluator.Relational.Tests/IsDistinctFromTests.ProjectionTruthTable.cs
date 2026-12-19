using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

public sealed partial class IsDistinctFromTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void NullSafeComparisonsShouldEvaluateMissingOuterRows(bool materialize)
    {
        const string select =
            "select l.Id as L,r.Id as R,l.K is distinct from r.K as D,"
            + "l.K is not distinct from r.K as N from values {(Id:1,K:1),(Id:1,K:1),(Id:2,K:2),(Id:3,K:null)} l "
            + "left join values {(Id:4,K:1),(Id:4,K:1),(Id:5,K:3),(Id:6,K:null)} r on l.K=r.K";
        var query = materialize ? "with q as (" + select + ") select q.* from q" : select;
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [1, 4, false, true],
            [1, 4, false, true],
            [1, 4, false, true],
            [1, 4, false, true],
            [2, null, true, false],
            [3, null, false, true]
        );
        TableMaterializationTestHelper.AssertColumns(
            result,
            ("L", typeof(int)),
            ("R", typeof(int?)),
            ("D", typeof(bool)),
            ("N", typeof(bool))
        );
    }

    private const string StringPairComparisons =
        "p.LeftValue is distinct from p.RightValue as IsDistinct, p.LeftValue is not distinct from p.RightValue as IsNotDistinct ";

    private const string StringPairsSource =
        "from values { (Case: 'null-null', LeftValue: null, RightValue: null), (Case: 'null-value', LeftValue: null, RightValue: 'x'), (Case: 'value-null', LeftValue: 'x', RightValue: null), (Case: 'same-value', LeftValue: 'x', RightValue: 'x'), (Case: 'different-value', LeftValue: 'x', RightValue: 'y') } p";

    [TestMethod]
    [TestProperty("CandidateId", "SPECSTRESS-2026-09-29-P1-0248")]
    public void OriginalNullSafeProjectionWithReservedCaseAlias_ShouldRejectDuringParsing()
    {
        const string query = "select p.Case as Case, " + StringPairComparisons + StringPairsSource;

        var exception = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, EmptySources()));

        MusoqExceptionAssertions.AssertSingleError(
            exception,
            DiagnosticCode.MQ2022_InvalidAlias,
            DiagnosticPhase.Parse,
            "alias"
        );
        MusoqExceptionAssertions.AssertHasGuidance(exception);
        Assert.AreEqual(17, exception.PrimaryEnvelope.Offset);
        Assert.AreEqual(4, exception.PrimaryEnvelope.Length);
    }

    [TestMethod]
    public void QuotingOnlyCaseOutputAlias_ShouldRejectReservedValuesField()
    {
        const string query = "select p.Case as [Case], " + StringPairComparisons + StringPairsSource;

        var exception = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, EmptySources()));

        MusoqExceptionAssertions.AssertSingleError(
            exception,
            DiagnosticCode.MQ2001_UnexpectedToken,
            DiagnosticPhase.Parse,
            "field name"
        );
        MusoqExceptionAssertions.AssertHasGuidance(exception);
        Assert.AreEqual(160, exception.PrimaryEnvelope.Offset);
        Assert.AreEqual(4, exception.PrimaryEnvelope.Length);
    }

    [TestMethod]
    public void ProjectedStringDistinctnessWithQuotedCaseIdentifiers_ShouldMatchNullSafeTruthTable()
    {
        var query =
            "select p.Case as [Case], "
            + StringPairComparisons
            + StringPairsSource.Replace("(Case:", "([Case]:", StringComparison.Ordinal);
        using var compiled = CreateAndRunVirtualMachine(query, EmptySources());

        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            result,
            ("Case", typeof(string)),
            ("IsDistinct", typeof(bool)),
            ("IsNotDistinct", typeof(bool))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            ["null-null", false, true],
            ["null-value", true, false],
            ["value-null", true, false],
            ["same-value", false, true],
            ["different-value", true, false]
        );
    }
}
