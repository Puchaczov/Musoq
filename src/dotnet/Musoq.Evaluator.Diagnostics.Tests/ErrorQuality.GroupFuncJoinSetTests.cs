using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

/// <summary>
///     Error Message Quality Audit — Phase 2: GROUP BY, Function Resolution, JOIN/APPLY, and Set Operations.
///     Covers: E-GROUP, E-FUNC, E-JOIN, E-SET categories.
/// </summary>
[global::Musoq.Tests.Common.CultureTestClass]
public class ErrorQualityGroupFuncJoinSetTests : BasicEntityTestBase
{
    #region Test Setup

    private static BasicSchemaProvider<BasicEntity> CreateSchemaProvider()
    {
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity("Warsaw", "Poland", 100) { Money = 1000.50m }] },
            { "#B", [new BasicEntity("Berlin", "Germany", 200) { Money = 2000.75m }] },
        };
        return new BasicSchemaProvider<BasicEntity>(sources);
    }

    private static QueryAnalyzer CreateAnalyzer()
    {
        return new QueryAnalyzer(CreateSchemaProvider());
    }

    private static void AssertHasErrorCode(QueryAnalysisResult result, DiagnosticCode expectedCode, string context)
    {
        DiagnosticContractTestAssertions.AssertErrorsHaveCode(result, expectedCode, context);
    }

    private static void AssertHasDiagnosticCode(QueryAnalysisResult result, DiagnosticCode expectedCode, string context)
    {
        _ = DiagnosticContractTestAssertions.AssertSingleError(result, expectedCode, context);
    }

    private static void AssertNoErrors(QueryAnalysisResult result)
    {
        if (result.HasErrors)
        {
            var errorMessages = string.Join("\n", result.Errors.Select(e => $"  [{e.Code}] {e.Message}"));
            Assert.Fail($"Expected no errors but got:\n{errorMessages}");
        }
    }

    #endregion

    // ============================================================================
    // E-GROUP: GROUP BY Semantic Errors
    // ============================================================================

    #region E-GROUP: GROUP BY semantic errors

    [TestMethod]
    public void E_GROUP_01_NonAggregatedColumnNotInGroupBy()
    {
        // Arrange — Column derived from grouped column
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, Population + 1 AS Next FROM #A.Entities() GROUP BY Name";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Standard SQL requires non-aggregated columns to appear in GROUP BY.
        // Musoq now enforces this: Population is not in GROUP BY and not inside an
        // aggregate, so MQ3012 should be reported.
        AssertHasErrorCode(
            result,
            DiagnosticCode.MQ3012_NonAggregateInSelect,
            "Population not in GROUP BY and not inside aggregate"
        );
    }

    [TestMethod]
    public void E_GROUP_03_HavingReferencingNonGroupedColumn()
    {
        // Arrange — HAVING referencing non-existent column
        var analyzer = CreateAnalyzer();
        var query = ("SELECT Name, Count(1) FROM #A.Entities()\n" + "GROUP BY Name\n" + "HAVING NonExistent > 5");

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report unknown column in HAVING
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3001_UnknownColumn, "non-existent column in HAVING");
    }

    [TestMethod]
    public void E_GROUP_04_AggregateInWhere()
    {
        // Arrange — Aggregate in WHERE (should be HAVING)
        var analyzer = CreateAnalyzer();
        var query = ("SELECT Name, Count(1) AS Cnt FROM #A.Entities()\n" + "GROUP BY Name\n" + "WHERE Count(1) > 2");

        // Act
        var result = analyzer.ValidateSyntax(query);

        // Assert — WHERE comes before GROUP BY; also aggregate not allowed in WHERE
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ2001_UnexpectedToken,
            "aggregate in WHERE should suggest HAVING"
        );
    }

    [TestMethod]
    public void E_GROUP_05_NestedAggregate()
    {
        // Arrange — Count(Sum(Population)) nested aggregate
        var analyzer = CreateAnalyzer();
        var query = "SELECT Count(Sum(Population)) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Musoq does not reject nested aggregate calls at analysis time.
        // The engine resolves aggregates as regular method calls, so Count(Sum(...))
        // is treated as Count applied to the result of Sum. While standard SQL forbids
        // nested aggregates, Musoq's method resolution handles this case.
        AssertNoErrors(result);
    }

    [TestMethod]
    public void E_GROUP_06_AggregateWithoutGroupBy()
    {
        // Arrange — Count(1) without GROUP BY (valid in standard SQL)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Count(1) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Aggregate without GROUP BY is valid in Musoq.
        // The engine implicitly creates a GROUP BY for the aggregation.
        AssertNoErrors(result);
    }

    [TestMethod]
    public void E_GROUP_07_GroupByExpressionMismatch()
    {
        // Arrange — GROUP BY on one expression, SELECT uses different form
        var analyzer = CreateAnalyzer();
        var query = "SELECT Population % 3, Count(1) FROM #A.Entities() GROUP BY (Population % 3)";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Parenthesized vs non-parenthesized GROUP BY expression matching
        // works correctly. `(Population % 3)` matches `Population % 3`.
        AssertNoErrors(result);
    }

    [TestMethod]
    public void E_GROUP_10_OrderByNonAggregatedWithGroupBy()
    {
        // Arrange — ORDER BY on column not in GROUP BY or aggregate
        var analyzer = CreateAnalyzer();
        var query = ("SELECT Name, Count(1) FROM #A.Entities()\n" + "GROUP BY Name\n" + "ORDER BY NonExistent");

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report unknown column in ORDER BY
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3001_UnknownColumn,
            "ORDER BY non-existent column with GROUP BY"
        );
    }

    #endregion

    // ============================================================================
    // E-FUNC: Function Resolution Errors
    // ============================================================================

    #region E-FUNC: Function resolution errors

    [TestMethod]
    public void E_FUNC_01_NonExistentFunction()
    {
        // Arrange — BananaFunction doesn't exist
        var analyzer = CreateAnalyzer();
        var query = "SELECT BananaFunction(Name) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report unknown function
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3086_UnknownCallable, "non-existent function BananaFunction");
    }

    [TestMethod]
    public void E_FUNC_02_WrongNumberOfArguments_TooFew()
    {
        // Arrange — Substring with only 1 arg (needs 3)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Substring(Name) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report wrong argument count
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3087_InvalidCallableArity, "Substring with too few arguments");
    }

    [TestMethod]
    public void E_FUNC_03_WrongNumberOfArguments_TooMany()
    {
        // Arrange — Substring with extra arguments
        var analyzer = CreateAnalyzer();
        var query = "SELECT Substring(Name, 0, 1, 'extra') FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report too many arguments
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3087_InvalidCallableArity,
            "Substring with too many arguments"
        );
    }

    [TestMethod]
    public void E_FUNC_04_AggregateWhenScalarExpected()
    {
        // Arrange — Count(1) + Population (mixing aggregate and non-aggregate)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Count(1) + Population FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Musoq allows mixing aggregate and non-aggregate expressions.
        // The engine does not enforce strict SQL rules about aggregate context.
        // Non-aggregated columns in the presence of aggregates are handled permissively,
        // similar to MySQL's non-strict SQL mode.
        AssertNoErrors(result);
    }

    [TestMethod]
    public void E_FUNC_05_WrongArgumentTypes()
    {
        // Arrange — Replace with wrong arg types
        var analyzer = CreateAnalyzer();
        var query = "SELECT Replace(42, 4, 5) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should explain argument type mismatch
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3088_NoMatchingCallableOverload,
            "Replace with integer arguments"
        );
    }

    [TestMethod]
    public void E_FUNC_06_MethodThatDoesntExistOnEntity()
    {
        // Arrange — BogusMethod() as entity method
        var analyzer = CreateAnalyzer();
        var query = "SELECT BogusMethod() FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report unknown method
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3086_UnknownCallable, "non-existent entity method");
    }

    #endregion

    // ============================================================================
    // E-JOIN: JOIN and APPLY Semantic Errors
    // ============================================================================

    #region E-JOIN: JOIN and APPLY semantic errors

    [TestMethod]
    public void E_JOIN_02_OnConditionNotBoolean()
    {
        // Arrange — ON condition that isn't boolean
        var analyzer = CreateAnalyzer();
        var query = (
            "SELECT a.Name, b.Name\n"
            + "FROM #A.Entities() a\n"
            + "INNER JOIN #B.Entities() b ON a.Population + b.Population"
        );

        // Act
        var result = analyzer.Analyze(query);

        var error = DiagnosticContractTestAssertions.AssertSingleError(
            result,
            DiagnosticCode.MQ3005_TypeMismatch,
            "non-Boolean JOIN ON condition"
        );
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.Contains("JOIN ON clause requires a boolean expression", error.Message);
        Assert.Contains("Decimal", error.Message);
    }

    [TestMethod]
    public void E_JOIN_03_OnConditionReferencingNonExistentTable()
    {
        // Arrange — ON condition referencing alias 'c' which doesn't exist
        var analyzer = CreateAnalyzer();
        var query = (
            "SELECT a.Name, b.Name\n" + "FROM #A.Entities() a\n" + "INNER JOIN #B.Entities() b ON c.Name = b.Name"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report unknown alias c
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3015_UnknownAlias, "ON condition with unknown alias c");
    }

    [TestMethod]
    public void E_JOIN_04_SelfJoinWithSameAlias()
    {
        // Arrange — Two tables with same alias
        var analyzer = CreateAnalyzer();
        var query = ("SELECT a.Name\n" + "FROM #A.Entities() a\n" + "INNER JOIN #B.Entities() a ON a.Name = a.Name");

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report duplicate alias
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3021_DuplicateAlias, "duplicate alias 'a' in JOIN");
    }

    [TestMethod]
    public void E_JOIN_08_MultipleJoinsWithConflictingAliases()
    {
        // Arrange — Third JOIN reuses alias 'a'
        var analyzer = CreateAnalyzer();
        var query = (
            "SELECT a.Name\n"
            + "FROM #A.Entities() a\n"
            + "INNER JOIN #A.Entities() b ON a.Name = b.Name\n"
            + "INNER JOIN #A.Entities() a ON b.Name = a.Name"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should report duplicate alias
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3021_DuplicateAlias,
            "conflicting alias 'a' in multiple JOINs"
        );
    }

    #endregion

    // ============================================================================
    // E-SET: Set Operation Semantic Errors
    // ============================================================================

    #region E-SET: Set operation semantic errors

    [TestMethod]
    public void E_SET_03_UnionColumnListReferencingNonExistentColumn()
    {
        // Arrange — UNION ALL with non-existent column in key list
        var analyzer = CreateAnalyzer();
        var query = (
            "SELECT Name FROM #A.Entities()\n" + "UNION ALL (NonExistent)\n" + "SELECT Name FROM #B.Entities()"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — invalid set-operator key columns should now be reported during analysis.
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3001_UnknownColumn, "non-existent set-operator key column");
    }

    [TestMethod]
    public void E_SET_05_EmptyColumnListInSetOperation_ShouldBeValid()
    {
        // Arrange — UNION ALL with empty column list
        var analyzer = CreateAnalyzer();
        var query = ("SELECT Name FROM #A.Entities()\n" + "UNION ALL ()\n" + "SELECT Name FROM #B.Entities()");

        // Act
        var result = analyzer.Analyze(query);

        // Assert — empty key list compares all projected fields
        AssertNoErrors(result);
    }

    #endregion
}
