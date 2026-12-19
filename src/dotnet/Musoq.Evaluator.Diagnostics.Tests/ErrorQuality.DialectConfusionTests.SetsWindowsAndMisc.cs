using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

public partial class ErrorQualityDialectConfusionTests
{
    #region P-SET: Set operations without column specification

    [TestMethod]
    public void P_SET_01_UnionAllWithoutColumnList()
    {
        // Arrange — UNION ALL without explicit column list (standard SQL style)
        var analyzer = CreateAnalyzer();
        var query =
            @"SELECT Name FROM #A.Entities()
UNION ALL
SELECT Name FROM #B.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — omitted keys compare all projected fields
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_SET_02_UnionWithoutAllAndColumnList()
    {
        // Arrange — UNION (no ALL) without column list
        var analyzer = CreateAnalyzer();
        var query =
            @"SELECT Name FROM #A.Entities()
UNION
SELECT Name FROM #B.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — omitted keys compare all projected fields
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_SET_03_ExceptWithoutColumnList()
    {
        // Arrange — EXCEPT without column list
        var analyzer = CreateAnalyzer();
        var query =
            @"SELECT Name FROM #A.Entities()
EXCEPT
SELECT Name FROM #B.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — omitted keys compare all projected fields
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_SET_04_IntersectWithoutColumnList()
    {
        // Arrange — INTERSECT without column list
        var analyzer = CreateAnalyzer();
        var query =
            @"SELECT Name FROM #A.Entities()
INTERSECT
SELECT Name FROM #B.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — omitted keys compare all projected fields
        AssertNoErrors(result);
    }

    #endregion

    #region P-WIN: Window functions (not supported)

    [TestMethod]
    public void P_WIN_01_RowNumber()
    {
        // Arrange — ROW_NUMBER() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, ROW_NUMBER() OVER (ORDER BY Name) AS RowNum FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_02_Rank()
    {
        // Arrange — RANK() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, RANK() OVER (ORDER BY Name) AS Rank FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_03_Lag()
    {
        // Arrange — LAG() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, LAG(Name, 1) OVER (ORDER BY Name) AS PrevName FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_04_Lead()
    {
        // Arrange — LEAD() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, LEAD(Name, 1) OVER (ORDER BY Name) AS NextName FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_05_SumOver_RunningTotal()
    {
        // Arrange — SUM() OVER (ORDER BY ...) for running total — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, Sum(Population) OVER (ORDER BY Name) AS RunningTotal FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_06_PartitionBy()
    {
        // Arrange — COUNT() OVER (PARTITION BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, Count(1) OVER (PARTITION BY City) AS GroupCount FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_07_Ntile()
    {
        // Arrange — NTILE() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, NTILE(4) OVER (ORDER BY Name) AS Quartile FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_WIN_08_DenseRank()
    {
        // Arrange — DENSE_RANK() OVER (ORDER BY ...) — now supported
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name, DENSE_RANK() OVER (ORDER BY Name) AS DenseRank FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Window functions are now supported
        AssertNoErrors(result);
    }

    #endregion

    #region P-MISC: Miscellaneous SQL dialect confusion

    [TestMethod]
    public void P_MISC_01_NotEquals_ExclamationEquals()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name FROM #A.Entities() WHERE Name != 'Warsaw'";

        var result = analyzer.Analyze(query);

        Assert.IsTrue(result.IsParsed);
        DiagnosticContractTestAssertions.AssertNoErrors(result, nameof(P_MISC_01_NotEquals_ExclamationEquals));
    }

    [TestMethod]
    public void P_MISC_02_DoubleEquals()
    {
        // Arrange — == instead of = (C#/JS habit)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name FROM #A.Entities() WHERE Name == 'Warsaw'";

        // Act
        var result = analyzer.ValidateSyntax(query);

        // Assert — Should error and suggest = instead of ==
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ2019_InvalidOperator, "== should suggest =");
    }

    [TestMethod]
    public void P_MISC_03_PipePipeConcatenation_ShouldExecuteSqlSyntax()
    {
        const string query = "SELECT 'hello' || ' ' || 'world' AS A FROM #A.Entities()";
        AssertNoErrors(CreateAnalyzer().Analyze(query));
        using var compiled = CreateAndRunVirtualMachine(query, schemaProvider: CreateSchemaProvider());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsInOrder(table, ["hello world"]);
    }

    [TestMethod]
    public void P_MISC_03_TriplePipe_ShouldRemainAnInvalidOperator()
    {
        const string query = "SELECT 'hello' ||| 'world' FROM #A.Entities()";
        var result = CreateAnalyzer().ValidateSyntax(query);

        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ2019_InvalidOperator,
            "consecutive concatenation/bitwise operators"
        );
    }

    [TestMethod]
    public void P_MISC_04_ILike_PostgresStyle()
    {
        // Arrange — ILIKE (PostgreSQL case-insensitive LIKE)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name FROM #A.Entities() WHERE Name ILIKE '%war%'";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should error and suggest LIKE with appropriate workaround
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ2001_UnexpectedToken, "ILIKE not supported, suggest LIKE");
    }

    [TestMethod]
    public void P_MISC_05_DoubleColonCasting_PostgresStyle()
    {
        // Arrange — :: for casting (PostgreSQL)
        var analyzer = CreateAnalyzer();
        var query = "SELECT Population::text FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should error and suggest ToString() or appropriate Cast function
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3090_UnsupportedCastTarget,
            ":: casting should suggest ToString() etc."
        );
    }

    [TestMethod]
    public void P_MISC_06_CastExpression()
    {
        // Arrange — CAST(x AS type) is standard SQL
        var analyzer = CreateAnalyzer();
        var query = "SELECT CAST(Population AS varchar) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should suggest ToInt32()/ToString()/etc.
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ2021_UnclosedFunctionCall,
            "CAST should suggest Musoq conversion functions"
        );
    }

    [TestMethod]
    public void P_MISC_07_ConvertFunction_SqlServerStyle()
    {
        // Arrange — CONVERT function (SQL Server)
        var analyzer = CreateAnalyzer();
        var query = "SELECT CONVERT(varchar, Population) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should suggest Musoq conversion functions.
        // CONVERT(varchar, Population) parses as a function call CONVERT with args,
        // but 'varchar' is treated as a column reference (unknown) and
        // the method CONVERT cannot be resolved.
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3001_UnknownColumn,
            "CONVERT should suggest Musoq conversion functions"
        );
    }

    [TestMethod]
    public void P_MISC_08_Coalesce()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT Coalesce(null, Name) FROM #A.Entities()";

        var result = analyzer.Analyze(query);

        Assert.IsTrue(result.IsParsed);
        DiagnosticContractTestAssertions.AssertNoErrors(result, nameof(P_MISC_08_Coalesce));
    }

    [TestMethod]
    public void P_MISC_09_IfNull_MySqlSqliteStyle()
    {
        // Arrange — IFNULL is a built-in Musoq function (IfNull<T>),
        // and now correctly resolves when the first argument is a null literal.
        var analyzer = CreateAnalyzer();
        var query = "SELECT IFNULL(null, Name) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — IfNull is supported natively in Musoq
        AssertNoErrors(result);
    }

    [TestMethod]
    public void P_MISC_10_Nvl_OracleStyle()
    {
        // Arrange — NVL (Oracle)
        var analyzer = CreateAnalyzer();
        var query = "SELECT NVL(null, Name) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should suggest Coalesce or Musoq equivalent
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3086_UnknownCallable,
            "NVL should suggest Coalesce or Musoq equivalent"
        );
    }

    [TestMethod]
    public void P_MISC_11_IsNull_SqlServerStyle()
    {
        // Arrange — ISNULL function (SQL Server)
        var analyzer = CreateAnalyzer();
        var query = "SELECT ISNULL(null, Name) FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should suggest Coalesce or Musoq equivalent
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3087_InvalidCallableArity,
            "ISNULL should suggest Coalesce or Musoq equivalent"
        );
    }

    [TestMethod]
    public void P_MISC_12_BetweenOperator()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name FROM #A.Entities() WHERE Population BETWEEN 50 AND 150";

        var result = analyzer.Analyze(query);

        Assert.IsTrue(result.IsParsed);
        DiagnosticContractTestAssertions.AssertNoErrors(result, nameof(P_MISC_12_BetweenOperator));
    }

    [TestMethod]
    public void P_MISC_13_DoubleQuotedIdentifiers()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT \"Name\" FROM #A.Entities()";

        var result = analyzer.Analyze(query);

        _ = DiagnosticContractTestAssertions.AssertSingleError(
            result,
            Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ1001_UnknownToken,
            nameof(P_MISC_13_DoubleQuotedIdentifiers)
        );
    }

    [TestMethod]
    public void P_MISC_14_BacktickIdentifiers_MySqlStyle()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT `Name` FROM #A.Entities()";

        var result = analyzer.ValidateSyntax(query);

        _ = DiagnosticContractTestAssertions.AssertSingleError(
            result,
            Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ1001_UnknownToken,
            nameof(P_MISC_14_BacktickIdentifiers_MySqlStyle)
        );
    }

    [TestMethod]
    public void P_MISC_15_StringAlias()
    {
        var analyzer = CreateAnalyzer();
        var query = "SELECT Name AS 'MyColumn' FROM #A.Entities()";

        var result = analyzer.Analyze(query);

        Assert.IsTrue(result.IsParsed);
        DiagnosticContractTestAssertions.AssertNoErrors(result, nameof(P_MISC_15_StringAlias));
    }

    [TestMethod]
    public void P_MISC_16_StringConcatWithPlus_TypeMismatch()
    {
        // Arrange — String concatenation with + on numbers without casting
        var analyzer = CreateAnalyzer();
        var query = "SELECT 'Value is: ' + Population FROM #A.Entities()";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Should suggest ToString() or Concat()
        AssertHasDiagnosticCode(
            result,
            DiagnosticCode.MQ3007_InvalidOperandTypes,
            "string + number should suggest ToString/Concat"
        );
    }

    #endregion
}
