using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime.Tables;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public partial class JoinRowPresencePredicateTests : BasicEntityTestBase
{
    [TestMethod]
    public void LeftJoin_CaseWhenRightAliasIsMissing_ShouldClassifyRows()
    {
        const string query = (
            "\n"
            + "select\n"
            + "    case when b is missing then 'LeftOnly' else 'Matched' end as State,\n"
            + "    a.Id,\n"
            + "    b.Id\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id"
        );

        var table = Run(
            query,
            CreateSources([new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }], [new BasicEntity { Id = 2 }])
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("State", typeof(string)),
            ("Id", typeof(int)),
            ("Id", typeof(int?))
        );
        AssertRows(table, ("LeftOnly", 1, null), ("Matched", 2, 2));
    }

    [TestMethod]
    public void RightJoin_CaseWhenLeftAliasIsMissing_ShouldClassifyRows()
    {
        const string query = (
            "\n"
            + "select\n"
            + "    case when a is missing then 'RightOnly' else 'Matched' end as State,\n"
            + "    a.Id,\n"
            + "    b.Id\n"
            + "from #A.entities() a\n"
            + "right join #B.entities() b on a.Id = b.Id"
        );

        var table = Run(
            query,
            CreateSources([new BasicEntity { Id = 2 }], [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }])
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("State", typeof(string)),
            ("Id", typeof(int?)),
            ("Id", typeof(int))
        );
        AssertRows(table, ("RightOnly", null, 1), ("Matched", 2, 2));
    }

    [TestMethod]
    public void FullOuterJoin_CaseWhenAliasesAreMissing_ShouldClassifyAllRowKinds()
    {
        const string query = (
            "\n"
            + "select\n"
            + "    case\n"
            + "        when b is missing then 'LeftOnly'\n"
            + "        when a is missing then 'RightOnly'\n"
            + "        else 'Matched'\n"
            + "    end as State,\n"
            + "    a.Id,\n"
            + "    b.Id\n"
            + "from #A.entities() a\n"
            + "full outer join #B.entities() b on a.Id = b.Id"
        );

        var table = Run(
            query,
            CreateSources(
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
                [new BasicEntity { Id = 2 }, new BasicEntity { Id = 3 }]
            )
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("State", typeof(string)),
            ("Id", typeof(int?)),
            ("Id", typeof(int?))
        );
        AssertRows(table, ("LeftOnly", 1, null), ("Matched", 2, 2), ("RightOnly", null, 3));
    }

    [TestMethod]
    public void LeftJoin_RowPresence_ShouldNotDependOnNullableColumnValues()
    {
        const string query = (
            "\n"
            + "select\n"
            + "    a.Id,\n"
            + "    case\n"
            + "        when b is present then 'Present'\n"
            + "        when b is missing then 'Missing'\n"
            + "        else 'Impossible'\n"
            + "    end as State,\n"
            + "    b.NullableValue\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id"
        );

        var table = Run(
            query,
            CreateSources(
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
                [new BasicEntity { Id = 1, NullableValue = null }]
            )
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Id", typeof(int)),
            ("State", typeof(string)),
            ("NullableValue", typeof(int?))
        );
        AssertRows(table, (1, "Present", null), (2, "Missing", null));
    }

    [TestMethod]
    public void FullOuterJoin_WhereAliasIsMissing_ShouldReturnOnlyRowsWithoutThatSide()
    {
        const string query = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "full outer join #B.entities() b on a.Id = b.Id\n"
            + "where b is missing"
        );

        var table = Run(
            query,
            CreateSources(
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
                [new BasicEntity { Id = 2 }, new BasicEntity { Id = 3 }]
            )
        );

        AssertFullOuterIdColumns(table);
        AssertRows(table, (1, null));
    }

    [TestMethod]
    public void LeftJoin_WhereRightAliasPresencePredicates_ShouldFilterRows()
    {
        const string missingQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id\n"
            + "where b is missing"
        );

        const string presentQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id\n"
            + "where b is present"
        );

        var sources = CreateSources(
            [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
            [new BasicEntity { Id = 2 }]
        );

        var missing = Run(missingQuery, sources);
        var present = Run(presentQuery, sources);

        TableMaterializationTestHelper.AssertColumns(missing, ("Id", typeof(int)), ("Id", typeof(int?)));
        AssertRows(missing, (1, null));
        TableMaterializationTestHelper.AssertColumns(present, ("Id", typeof(int)), ("Id", typeof(int?)));
        AssertRows(present, (2, 2));
    }

    [TestMethod]
    public void RightJoin_WhereLeftAliasPresencePredicates_ShouldFilterRows()
    {
        const string missingQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "right join #B.entities() b on a.Id = b.Id\n"
            + "where a is missing"
        );

        const string presentQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "right join #B.entities() b on a.Id = b.Id\n"
            + "where a is present"
        );

        var sources = CreateSources(
            [new BasicEntity { Id = 2 }],
            [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }]
        );

        var missing = Run(missingQuery, sources);
        var present = Run(presentQuery, sources);

        TableMaterializationTestHelper.AssertColumns(missing, ("Id", typeof(int?)), ("Id", typeof(int)));
        AssertRows(missing, (null, 1));
        TableMaterializationTestHelper.AssertColumns(present, ("Id", typeof(int?)), ("Id", typeof(int)));
        AssertRows(present, (2, 2));
    }

    [TestMethod]
    public void FullOuterJoin_WhereAliasPresencePredicates_ShouldFilterRows()
    {
        const string leftMissingQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "full outer join #B.entities() b on a.Id = b.Id\n"
            + "where a is missing"
        );

        const string bothPresentQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "full outer join #B.entities() b on a.Id = b.Id\n"
            + "where a is present and b is present"
        );

        var sources = CreateSources(
            [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
            [new BasicEntity { Id = 2 }, new BasicEntity { Id = 3 }]
        );

        var leftMissing = Run(leftMissingQuery, sources);
        var bothPresent = Run(bothPresentQuery, sources);

        AssertFullOuterIdColumns(leftMissing);
        AssertRows(leftMissing, (null, 3));
        AssertFullOuterIdColumns(bothPresent);
        AssertRows(bothPresent, (2, 2));
    }

    [TestMethod]
    public void AsOfLeftJoin_WhereRightAliasPresencePredicates_ShouldFilterRows()
    {
        const string missingQuery = (
            "\n"
            + "select a.Name, b.Name\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Population >= b.Population\n"
            + "where b is missing"
        );

        const string presentQuery = (
            "\n"
            + "select a.Name, b.Name\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Population >= b.Population\n"
            + "where b is present"
        );

        var sources = CreateSources(
            [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 1 }],
            [new BasicEntity { Name = "B1", Population = 50 }]
        );

        var missing = Run(missingQuery, sources);
        var present = Run(presentQuery, sources);

        TableMaterializationTestHelper.AssertColumns(missing, ("Name", typeof(string)), ("Name", typeof(string)));
        AssertRows(missing, ("A2", null));
        TableMaterializationTestHelper.AssertColumns(present, ("Name", typeof(string)), ("Name", typeof(string)));
        AssertRows(present, ("A1", "B1"));
    }

    [TestMethod]
    public void RowPresence_WithSingleSourceAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = "select a.Id from #A.entities() a where a is missing";

        AssertAlwaysPresentAliasRejected(query, "a");
    }

    [TestMethod]
    public void RowPresence_WithInnerJoinAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n"
            + "select a.Id\n"
            + "from #A.entities() a\n"
            + "inner join #B.entities() b on a.Id = b.Id\n"
            + "where b is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "b");
    }

    [TestMethod]
    public void RowPresence_WithCrossJoinAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n" + "select a.Id\n" + "from #A.entities() a\n" + "cross join #B.entities() b\n" + "where b is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "b");
    }

    [TestMethod]
    public void RowPresence_WithAsOfJoinAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n"
            + "select a.Id\n"
            + "from #A.entities() a\n"
            + "asof join #B.entities() b on a.Population >= b.Population\n"
            + "where b is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "b");
    }

    [TestMethod]
    public void RowPresence_WithPreservedOuterJoinAlias_ShouldReportAlwaysPresentAlias()
    {
        const string leftJoinQuery = (
            "\n"
            + "select a.Id\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id\n"
            + "where a is missing"
        );

        const string rightJoinQuery = (
            "\n"
            + "select b.Id\n"
            + "from #A.entities() a\n"
            + "right join #B.entities() b on a.Id = b.Id\n"
            + "where b is missing"
        );

        const string asOfLeftJoinQuery = (
            "\n"
            + "select a.Id\n"
            + "from #A.entities() a\n"
            + "asof left join #B.entities() b on a.Population >= b.Population\n"
            + "where a is missing"
        );

        AssertAlwaysPresentAliasRejected(leftJoinQuery, "a");
        AssertAlwaysPresentAliasRejected(rightJoinQuery, "b");
        AssertAlwaysPresentAliasRejected(asOfLeftJoinQuery, "a");
    }

    [TestMethod]
    public void RowPresence_InSameJoinOnClause_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n" + "select a.Id\n" + "from #A.entities() a\n" + "left join #B.entities() b on b is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "b");
    }

    [TestMethod]
    public void OuterApply_WhereRightAliasPresencePredicates_ShouldFilterRows()
    {
        const string missingQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "outer apply #B.entities() b\n"
            + "where b is missing"
        );

        const string presentQuery = (
            "\n"
            + "select a.Id, b.Id\n"
            + "from #A.entities() a\n"
            + "outer apply #B.entities() b\n"
            + "where b is present"
        );

        var missing = Run(missingQuery, CreateSources([new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }], []));
        var present = Run(
            presentQuery,
            CreateSources([new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }], [new BasicEntity { Id = 10 }])
        );

        TableMaterializationTestHelper.AssertColumns(missing, ("Id", typeof(int)), ("Id", typeof(int?)));
        AssertRows(missing, (1, null), (2, null));
        TableMaterializationTestHelper.AssertColumns(present, ("Id", typeof(int)), ("Id", typeof(int?)));
        AssertRows(present, (1, 10), (2, 10));
    }

    [TestMethod]
    public void RowPresence_WithCrossApplyAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n" + "select a.Id\n" + "from #A.entities() a\n" + "cross apply #B.entities() b\n" + "where b is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "b");
    }

    [TestMethod]
    public void RowPresence_WithPreservedOuterApplyAlias_ShouldReportAlwaysPresentAlias()
    {
        const string query = (
            "\n" + "select a.Id\n" + "from #A.entities() a\n" + "outer apply #B.entities() b\n" + "where a is missing"
        );

        AssertAlwaysPresentAliasRejected(query, "a");
    }

    [TestMethod]
    public void RowPresence_FromEarlierLeftJoin_ShouldRemainValidAfterLaterInnerJoin()
    {
        const string query = (
            "\n"
            + "select a.Id, b.Id, c.Id\n"
            + "from #A.entities() a\n"
            + "left join #B.entities() b on a.Id = b.Id\n"
            + "inner join #C.entities() c on a.Id = c.Id\n"
            + "where b is missing"
        );

        var table = Run(
            query,
            CreateSources(
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
                [new BasicEntity { Id = 2 }],
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }]
            )
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Id", typeof(int)),
            ("Id", typeof(int?)),
            ("Id", typeof(int))
        );
        AssertThreeWayRows(table, (1, null, 1));
    }

    [TestMethod]
    public void RowPresence_FromEarlierOuterApply_ShouldRemainValidAfterLaterInnerJoin()
    {
        const string query = (
            "\n"
            + "select a.Id, b.Id, c.Id\n"
            + "from #A.entities() a\n"
            + "outer apply #B.entities() b\n"
            + "inner join #C.entities() c on a.Id = c.Id\n"
            + "where b is missing"
        );

        var table = Run(
            query,
            CreateSources(
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }],
                [],
                [new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }]
            )
        );

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Id", typeof(int)),
            ("Id", typeof(int?)),
            ("Id", typeof(int))
        );
        AssertThreeWayRows(table, (1, null, 1), (2, null, 2));
    }

    [TestMethod]
    public void RowPresence_InsideCteWithLeftJoin_ShouldRemainValid()
    {
        const string query = (
            "\n"
            + "with leftOnly as (\n"
            + "    select a.Id as Id\n"
            + "    from #A.entities() a\n"
            + "    left join #B.entities() b on a.Id = b.Id\n"
            + "    where b is missing\n"
            + ")\n"
            + "select Id from leftOnly"
        );

        var table = Run(
            query,
            CreateSources([new BasicEntity { Id = 1 }, new BasicEntity { Id = 2 }], [new BasicEntity { Id = 2 }])
        );

        TableMaterializationTestHelper.AssertColumns(table, ("Id", typeof(int)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1]);
    }

    [TestMethod]
    public void RowPresence_WithUnknownAlias_ShouldReportReadableUnknownAlias()
    {
        const string query = (
            "\n" + "select bb is missing\n" + "from #A.entities() a\n" + "left join #B.entities() b on a.Id = b.Id"
        );

        var ex = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, CreateSources([], [])));

        AssertErrorEnvelope(ex, DiagnosticCode.MQ3015_UnknownAlias, DiagnosticPhase.Bind, "bb");
        AssertMessageContains(ex, "Did you mean 'b'");
    }

    [TestMethod]
    public void RowPresence_WithScalarExpression_ShouldReportReadableMisuse()
    {
        const string query = "select a.Id is missing from #A.entities() a";

        var ex = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, CreateSources([], [])));

        AssertErrorEnvelope(ex, DiagnosticCode.MQ3007_InvalidOperandTypes, DiagnosticPhase.Bind, "source alias");
        AssertMessageContains(ex, "outer join");
    }

    private Table Run(string query, IDictionary<string, IEnumerable<BasicEntity>> sources)
    {
        var vm = CreateAndRunVirtualMachine(query, sources);
        return TableMaterializationTestHelper.Materialize(vm.RunTable(TestContext.CancellationToken));
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateSources(
        IEnumerable<BasicEntity> left,
        IEnumerable<BasicEntity> right
    )
    {
        return new Dictionary<string, IEnumerable<BasicEntity>> { { "#A", left }, { "#B", right } };
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateSources(
        IEnumerable<BasicEntity> left,
        IEnumerable<BasicEntity> right,
        IEnumerable<BasicEntity> third
    )
    {
        return new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", left },
            { "#B", right },
            { "#C", third },
        };
    }

    private static void AssertRows(Table table, params (string State, int? LeftId, int? RightId)[] expected)
    {
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            expected.Select(static row => new object?[] { row.State, row.LeftId, row.RightId }).ToArray()
        );
    }

    private static void AssertRows(Table table, params (int? LeftId, int? RightId)[] expected)
    {
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            expected.Select(static row => new object?[] { row.LeftId, row.RightId }).ToArray()
        );
    }

    private static void AssertRows(Table table, params (int Id, string State, int? NullableValue)[] expected)
    {
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            expected.Select(static row => new object?[] { row.Id, row.State, row.NullableValue }).ToArray()
        );
    }

    private static void AssertThreeWayRows(Table table, params (int LeftId, int? RightId, int ThirdId)[] expected)
    {
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            expected.Select(static row => new object?[] { row.LeftId, row.RightId, row.ThirdId }).ToArray()
        );
    }

    private static void AssertRows(Table table, params (string? LeftName, string? RightName)[] expected)
    {
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            expected.Select(static row => new object?[] { row.LeftName, row.RightName }).ToArray()
        );
    }

    private static void AssertFullOuterIdColumns(Table table)
    {
        TableMaterializationTestHelper.AssertColumns(table, ("Id", typeof(int?)), ("Id", typeof(int?)));
    }

    private void AssertAlwaysPresentAliasRejected(string query, string alias)
    {
        var ex = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, CreateSources([], [])));
        var expectedMessage =
            $"Row presence predicates require an alias that can be absent because of LEFT, RIGHT, FULL, ASOF LEFT JOIN, or OUTER APPLY. Alias '{alias}' is always present in this scope.";

        AssertErrorEnvelope(ex, DiagnosticCode.MQ3007_InvalidOperandTypes, DiagnosticPhase.Bind, alias);
        Assert.AreEqual(expectedMessage, ex.PrimaryEnvelope.Message);
    }
}
