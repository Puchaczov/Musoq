using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class InterpretationApplyCardinalityTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("c", "CROSS APPLY Parse")]
    [DataRow("c", "OUTER APPLY TryParse")]
    [DataRow("x", "OUTER APPLY TryParse")]
    public void DifferentTextSchemasShouldResolveAliasesWithinEachQuery(string innerAlias, string apply)
    {
        var sql = $$"""
            text Payload { Body: rest };
            text Word { TokenText: rest }
            WITH Words AS (
                SELECT {{innerAlias}}.Body AS WordText
                FROM values { (RawText: 'alpha'), (RawText: 'beta') } t
                CROSS APPLY Parse<Payload>(t.RawText) {{innerAlias}}
            )
            SELECT c.TokenText AS ParsedWord
            FROM Words w
            {{apply}}<Word>(w.WordText) c
            """;

        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["alpha"], ["beta"]);
    }

    [TestMethod]
    public void ParseInsideCteShouldKeepItsFieldsWhenSplitReusesTheAlias()
    {
        const string sql = """
            text Word { TokenText: rest }
            WITH Words AS (
                SELECT c.TokenText AS WordText
                FROM values { (WordsCsv: 'alpha,beta') } t
                CROSS APPLY Parse<Word>(t.WordsCsv) c
            )
            SELECT c.Value AS ParsedWord
            FROM Words w
            CROSS APPLY w.Split(w.WordText, ',') c
            """;

        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["alpha"], ["beta"]);
    }

    [TestMethod]
    [DataRow("c", "OUTER APPLY TryParse")]
    [DataRow("c", "CROSS APPLY Parse")]
    [DataRow("x", "OUTER APPLY TryParse")]
    public void ApplyAliasAcrossCteShouldBindEachSourceIndependently(string innerAlias, string apply)
    {
        var sql = $$"""
            text Word { TokenText: rest }
            WITH Words AS (
                SELECT {{innerAlias}}.Value AS WordText
                FROM values { (WordsCsv: 'alpha,beta') } t
                CROSS APPLY t.Split(t.WordsCsv, ',') {{innerAlias}}
            )
            SELECT c.TokenText AS ParsedWord
            FROM Words w
            {{apply}}<Word>(w.WordText) c
            """;

        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["alpha"], ["beta"]);
    }

    [TestMethod]
    [DataRow("unpivot")]
    [DataRow("cte")]
    [DataRow("select")]
    public void UnpivotAfterJoinAndApplyShouldKeepJoinedRows(string form)
    {
        const string schema = "text Rec { V: chars[1] };";
        const string source = """
            values {(K:1),(K:2),(K:2)} s
            left join values {(K:1,S:'x'),(K:1,S:'x')} b on s.K=b.K
            outer apply TryParse<Rec>(b.S) r with ordinality
            """;
        var statement = form switch
        {
            "cte" => $"""
                with c as (select s.K, b.K as M, r.Ordinal as O, r.V from {source})
                unpivot c s on Label in (s.V) using Value keep s.K, s.M, s.O
                """,
            "select" => $"select s.K, b.K as M, r.Ordinal as O, 'V' as Label, r.V from {source}",
            _ => $"unpivot {source} on Label in (r.V) using Value keep s.K, b.K as M, r.Ordinal as O",
        };
        using var query = CreateAndRunVirtualMachine(schema + statement, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [1, 1, 0, "V", "x"],
            [1, 1, 0, "V", "x"],
            [2, null, null, "V", null],
            [2, null, null, "V", null]
        );
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void UnpivotOverChainedOuterAppliesShouldKeepIndependentOrdinals(bool materialize)
    {
        const string schema = "binary Item { V: byte }; binary Rec { N: byte, A: Item[N] };";
        const string source = """
            values {(K:1,S:'022a2a'),(K:2,S:'00'),(K:3,S:''),(K:3,S:'')} s
            outer apply TryInterpret<Rec>(FromHexToBytes(s.S)) r with ordinality
            outer apply r.A a with ordinality
            """;
        var statement = materialize
            ? $"""
                with c as (select s.K, r.Ordinal as R, a.Ordinal as A, a.V from {source})
                unpivot c s on Label in (s.V) using Value keep s.K, s.R, s.A
                """
            : $"""
                unpivot {source}
                on Label in (a.V) using Value keep s.K, r.Ordinal as R, a.Ordinal as A
                """;
        using var query = CreateAndRunVirtualMachine(schema + statement, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [1, 0, 0, "V", (byte)42],
            [1, 0, 1, "V", (byte)42],
            [2, 0, null, "V", null],
            [3, null, null, "V", null],
            [3, null, null, "V", null]
        );
    }

    [TestMethod]
    [DataRow(
        "unpivot values {(K:1,S:'x'),(K:2,S:''),(K:2,S:'')} s outer apply TryParse<Rec>(s.S) r with ordinality "
            + "on Label in (r.V) using Value keep s.K, r.Ordinal"
    )]
    [DataRow(
        "with c as (select s.K, r.V, r.Ordinal from values {(K:1,S:'x'),(K:2,S:''),(K:2,S:'')} s "
            + "outer apply TryParse<Rec>(s.S) r with ordinality) "
            + "unpivot c s on Label in (s.V) using Value keep s.K, s.Ordinal"
    )]
    public void UnpivotOverOuterApplyShouldKeepOrdinality(string statement)
    {
        using var query = CreateAndRunVirtualMachine("text Rec { V: chars[1] }; " + statement, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [1, 0, "V", "x"],
            [2, null, "V", null],
            [2, null, "V", null]
        );
    }

    [TestMethod]
    [DataRow(
        "unpivot values {(K:1,S:'x'),(K:2,S:''),(K:2,S:'')} s outer apply TryParse<Rec>(s.S) r "
            + "on Label in (r.V) using Value keep s.K"
    )]
    [DataRow(
        "with c as (select s.K, r.V from values {(K:1,S:'x'),(K:2,S:''),(K:2,S:'')} s "
            + "outer apply TryParse<Rec>(s.S) r) unpivot c s on Label in (s.V) using Value keep s.K"
    )]
    public void UnpivotOverTolerantOuterApplyShouldKeepDuplicateNullExtendedRows(string statement)
    {
        using var query = CreateAndRunVirtualMachine("text Rec { V: chars[1] }; " + statement, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, "V", "x"], [2, "V", null], [2, "V", null]);
    }

    [TestMethod]
    [DataRow("text R { V: chars[1] };", "Parse<R>('a')", "TryParse<R>(s.S)", "a", "cross")]
    [DataRow("text R { V: chars[1] };", "Parse<R>('a')", "TryParse<R>(s.S)", "a", "outer")]
    [DataRow(
        "binary R { V: byte };",
        "Interpret<R>(FromHexToBytes('2a'))",
        "TryInterpret<R>(FromHexToBytes(s.S))",
        "2a",
        "cross"
    )]
    [DataRow(
        "binary R { V: byte };",
        "Interpret<R>(FromHexToBytes('2a'))",
        "TryInterpret<R>(FromHexToBytes(s.S))",
        "2a",
        "outer"
    )]
    public void ChainedInterpretationWithUnusedAlias_ShouldStillFilterOrPreserveRows(
        string declarations,
        string first,
        string second,
        string valid,
        string apply
    )
    {
        var sql = $$"""
            {{declarations}}
            select s.K from values { (K:1,S:'{{valid}}'), (K:0,S:''), (K:0,S:'') } s
            cross apply {{first}} a {{apply}} apply {{second}} r
            """;

        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        object?[][] expected =
            apply == "outer"
                ?
                [
                    [1],
                    [0],
                    [0],
                ]
                :
                [
                    [1],
                ];
        TableMaterializationTestHelper.AssertRowsUnordered(table, expected);
    }
}
