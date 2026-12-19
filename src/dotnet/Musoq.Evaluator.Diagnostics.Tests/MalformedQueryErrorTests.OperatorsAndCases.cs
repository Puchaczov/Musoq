using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Parser.Diagnostics;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

public partial class MalformedQueryErrorTests
{
    #region BETWEEN operator errors

    [TestMethod]
    public void WhenBetweenMissingUpperBound_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT Name FROM #test.people() WHERE Age BETWEEN 20 AND")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2020_MissingOperand,
            DiagnosticPhase.Parse,
            "missing its right operand"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenBetweenMissingLowerBound_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT Name FROM #test.people() WHERE Age BETWEEN AND 30")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2020_MissingOperand,
            DiagnosticPhase.Parse,
            "missing its right operand"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenBetweenMissingAndKeyword_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT Name FROM #test.people() WHERE Age BETWEEN 20 30")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2018_MissingOperator, DiagnosticPhase.Parse, "Two operands");
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenBetweenMissingBothBounds_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT Name FROM #test.people() WHERE Age BETWEEN")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2020_MissingOperand,
            DiagnosticPhase.Parse,
            "missing its right operand"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenBetweenMissingLeftOperand_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT Name FROM #test.people() WHERE BETWEEN 20 AND 30")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "cannot be used here");
        AssertHasGuidance(ex);
    }

    #endregion

    #region Legacy prefix ::N syntax errors

    [TestMethod]
    public void WhenLegacyPrefixDoubleColonNumberInSelect_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT ::5, Count(1) FROM #test.people() GROUP BY City")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "DoubleColon");
    }

    [TestMethod]
    public void WhenLegacyPrefixDoubleColonNumberWithoutGroupBy_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() => CompileQuery("SELECT ::1 FROM #test.people()"));

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "DoubleColon");
    }

    [TestMethod]
    public void WhenLegacyPrefixDoubleColonZero_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT ::0, Count(1) FROM #test.people() GROUP BY City")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "DoubleColon");
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenLegacyPrefixDoubleColonNegative_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT ::-1, Count(1) FROM #test.people() GROUP BY City")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "DoubleColon");
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenExplicitGroupKey_ShouldSucceed()
    {
        var vm = CompileQuery("SELECT City, Count(1) FROM #test.people() GROUP BY City");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(3, table.Count);
        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("Count(1)", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["London", 2L], ["Paris", 2L], ["Berlin", 1L]);
    }

    #endregion

    #region CASE WHEN without ELSE

    [TestMethod]
    public void WhenCaseWhenWithoutElse_ShouldReturnImplicitNull()
    {
        using var query = CompileQuery("SELECT CASE WHEN Age > 25 THEN 'old' END AS Category FROM #test.people()");
        using var table = query.RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [null], ["old"], ["old"], ["old"], ["old"]);
    }

    [TestMethod]
    public void WhenCaseWhenMultipleBranchesWithoutElse_ShouldReturnFirstMatchOrNull()
    {
        using var query = CompileQuery(
            "SELECT CASE WHEN Age > 40 THEN 'senior' WHEN Age > 25 THEN 'mid' END AS Category FROM #test.people()"
        );
        using var table = query.RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [null], ["mid"], ["mid"], ["senior"], ["mid"]);
    }

    [TestMethod]
    public void WhenSimpleCaseWithoutElse_ShouldReturnMatchOrNull()
    {
        using var query = CompileQuery(
            "SELECT CASE Age WHEN 25 THEN 'young' WHEN 35 THEN 'mid' END AS Category FROM #test.people()"
        );
        using var table = query.RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["young"], ["mid"], [null], [null], [null]);
    }

    #endregion

    #region Simple CASE expression errors

    [TestMethod]
    public void WhenSimpleCaseValid_ShouldSucceed()
    {
        var vm = CompileQuery(
            "SELECT CASE City WHEN 'London' THEN 'UK' WHEN 'Paris' THEN 'FR' ELSE 'Other' END FROM #test.people()"
        );
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(5, table.Count);
        Assert.AreEqual(typeof(string), table.Columns.Single().ColumnType);
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["UK"], ["FR"], ["UK"], ["Other"], ["FR"]);
    }

    [TestMethod]
    public void WhenSimpleCaseMissingInputExpression_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT CASE THEN 'yes' ELSE 'no' END FROM #test.people()")
        );

        AssertErrorEnvelope(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse, "cannot be used here");
        AssertHasGuidance(ex);
    }

    #endregion

    #region Numeric literal edge cases

    [TestMethod]
    public void WhenHexLiteralOverflow_ShouldThrowError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT 0xFFFFFFFFFFFFFFFFFF FROM #test.single()")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenBinaryLiteralOverflow_ShouldThrowError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery(
                "SELECT 0b11111111111111111111111111111111111111111111111111111111111111111 FROM #test.single()"
            )
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenOctalLiteralOverflow_ShouldThrowError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT 0o7777777777777777777777 FROM #test.single()")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    #endregion

    #region CONTAINS operator errors

    [TestMethod]
    public void WhenContainsWithEmptyArgList_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT * FROM #test.people() WHERE Name CONTAINS ()")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2037_EmptyPredicateListNotAllowed,
            DiagnosticPhase.Parse,
            "CONTAINS requires at least one argument"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void WhenContainsMissingParentheses_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT * FROM #test.people() WHERE Name CONTAINS 'Alice'")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2002_MissingToken,
            DiagnosticPhase.Parse,
            "CONTAINS requires a parenthesized value list"
        );
        AssertHasGuidance(ex);
    }

    #endregion

    #region IN operator edge cases

    [TestMethod]
    public void WhenInWithEmptyList_ShouldThrowError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() => CompileQuery("SELECT * FROM #test.people() WHERE Age IN ()"));

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2037_EmptyPredicateListNotAllowed,
            DiagnosticPhase.Parse,
            "IN does not support an empty value list"
        );
    }

    [TestMethod]
    public void WhenNotInWithEmptyList_ShouldThrowError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT * FROM #test.people() WHERE Age NOT IN ()")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2037_EmptyPredicateListNotAllowed,
            DiagnosticPhase.Parse,
            "NOT IN does not support an empty value list"
        );
    }

    [TestMethod]
    public void WhenInWithUnclosedParenthesis_ShouldThrowParseError()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            CompileQuery("SELECT * FROM #test.people() WHERE Age IN (25, 30")
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ2001_UnexpectedToken,
            DiagnosticPhase.Parse,
            "Expected token is RightParenthesis"
        );
        AssertHasGuidance(ex);
    }

    #endregion

    #region NULL literal edge cases

    [TestMethod]
    public void WhenNullInArithmetic_ShouldReturnNull()
    {
        var vm = CompileQuery("SELECT NULL + 1 FROM #test.single()");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(typeof(int?), table.Columns.Single().ColumnType);
        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { null });
    }

    [TestMethod]
    public void WhenNullComparedToNull_ShouldReturnNoRowsBecauseResultIsUnknown()
    {
        var vm = CompileQuery("SELECT 1 FROM #test.people() WHERE NULL = NULL");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(0, table.Count);
    }

    [TestMethod]
    public void WhenIsNullOnNonNullableColumn_ShouldSucceed()
    {
        var vm = CompileQuery("SELECT Name FROM #test.people() WHERE Name IS NOT NULL");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(5, table.Count);
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["Alice"], ["Bob"], ["Charlie"], ["Diana"], ["Eve"]);
    }

    #endregion

    #region LIKE/RLIKE with NULL patterns

    [TestMethod]
    public void WhenLikeWithNullPattern_ShouldReturnEmpty()
    {
        var vm = CompileQuery("SELECT Name FROM #test.people() WHERE Name LIKE NULL");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(0, table.Count);
    }

    [TestMethod]
    public void WhenRlikeWithNullPattern_ShouldReturnEmpty()
    {
        var vm = CompileQuery("SELECT Name FROM #test.people() WHERE Name RLIKE NULL");
        var table = vm.RunTable(TokenSource.Token);

        Assert.AreEqual(0, table.Count);
    }

    #endregion
}
