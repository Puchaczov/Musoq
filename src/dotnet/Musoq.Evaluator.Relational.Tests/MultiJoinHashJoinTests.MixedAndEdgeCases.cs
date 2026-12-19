using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class MultiJoinHashJoinTests
{
    #region Mixed Join Type Tests (Inner + Outer)

    /// <summary>
    ///     Tests mixed join: A INNER JOIN B LEFT OUTER JOIN C
    /// </summary>
    [TestMethod]
    public void InnerJoinThenLeftOuterJoin_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            INNER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            LEFT OUTER JOIN #C.Entities() c ON b.Population = c.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 100 }, new BasicEntity { Name = "B2", Population = 200 }]
            },
            { "#C", [new BasicEntity { Name = "C1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", "B1", "C1"], ["A2", "B2", null]);
    }

    /// <summary>
    ///     Tests mixed join: A LEFT OUTER JOIN B INNER JOIN C
    /// </summary>
    [TestMethod]
    public void LeftOuterJoinThenInnerJoin_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            LEFT OUTER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            INNER JOIN #C.Entities() c ON a.Population = c.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
            {
                "#C",
                [new BasicEntity { Name = "C1", Population = 100 }, new BasicEntity { Name = "C2", Population = 200 }]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", "B1", "C1"], ["A2", null, "C2"]);
    }

    /// <summary>
    ///     Tests mixed join: A LEFT OUTER JOIN B LEFT OUTER JOIN C
    /// </summary>
    [TestMethod]
    public void DoubleLeftOuterJoin_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            LEFT OUTER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            LEFT OUTER JOIN #C.Entities() c ON a.Population = c.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity { Name = "A1", Population = 100 },
                    new BasicEntity { Name = "A2", Population = 200 },
                    new BasicEntity { Name = "A3", Population = 300 },
                ]
            },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
            {
                "#C",
                [new BasicEntity { Name = "C1", Population = 100 }, new BasicEntity { Name = "C2", Population = 200 }]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["A1", "B1", "C1"],
            ["A2", null, "C2"],
            ["A3", null, null]
        );
    }

    /// <summary>
    ///     Tests triple outer join: A LEFT OUTER JOIN B LEFT OUTER JOIN C LEFT OUTER JOIN D
    /// </summary>
    [TestMethod]
    public void TripleLeftOuterJoin_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name, d.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            LEFT OUTER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            LEFT OUTER JOIN #C.Entities() c ON a.Population = c.Population\n"
            + "            LEFT OUTER JOIN #D.Entities() d ON a.Population = d.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            { "#B", [new BasicEntity { Name = "B1", Population = 100 }] },
            { "#C", [new BasicEntity { Name = "C1", Population = 100 }] },
            { "#D", [new BasicEntity { Name = "D1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", "B1", "C1", "D1"], ["A2", null, null, null]);
    }

    /// <summary>
    ///     Tests right outer join: A RIGHT OUTER JOIN B RIGHT OUTER JOIN C
    /// </summary>
    [TestMethod]
    public void DoubleRightOuterJoin_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            RIGHT OUTER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            RIGHT OUTER JOIN #C.Entities() c ON b.Population = c.Population\n"
            + "            ORDER BY c.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 100 }] },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 100 }, new BasicEntity { Name = "B2", Population = 200 }]
            },
            {
                "#C",
                [
                    new BasicEntity { Name = "C1", Population = 100 },
                    new BasicEntity { Name = "C2", Population = 200 },
                    new BasicEntity { Name = "C3", Population = 300 },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["A1", "B1", "C1"],
            [null, "B2", "C2"],
            [null, null, "C3"]
        );
    }

    #endregion

    #region Edge Cases

    /// <summary>
    ///     Tests three-way join where one table is empty.
    /// </summary>
    [TestMethod]
    public void ThreeWayInnerJoin_WithEmptyMiddleTable_ShouldReturnEmpty()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            INNER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            INNER JOIN #C.Entities() c ON b.Population = c.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 100 }] },
            { "#B", [] },
            { "#C", [new BasicEntity { Name = "C1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table);
    }

    /// <summary>
    ///     Tests three-way left outer join where middle table is empty.
    /// </summary>
    [TestMethod]
    public void ThreeWayLeftOuterJoin_WithEmptyMiddleTable_ShouldPreserveLeftRows()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            LEFT OUTER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            LEFT OUTER JOIN #C.Entities() c ON a.Population = c.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            { "#B", [] },
            { "#C", [new BasicEntity { Name = "C1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A1", null, "C1"], ["A2", null, null]);
    }

    /// <summary>
    ///     Tests multi-join with duplicate key values in one table.
    /// </summary>
    [TestMethod]
    public void ThreeWayInnerJoin_WithDuplicateKeys_ShouldProduceCartesianProduct()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, b.Name, c.Name\n"
            + "            FROM #A.Entities() a\n"
            + "            INNER JOIN #B.Entities() b ON a.Population = b.Population\n"
            + "            INNER JOIN #C.Entities() c ON b.Population = c.Population\n"
            + "            ORDER BY a.Name, b.Name, c.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 100 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 100 }, new BasicEntity { Name = "B2", Population = 100 }]
            },
            { "#C", [new BasicEntity { Name = "C1", Population = 100 }] },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("Name", typeof(string)),
            ("Name", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["A1", "B1", "C1"],
            ["A1", "B2", "C1"],
            ["A2", "B1", "C1"],
            ["A2", "B2", "C1"]
        );
    }

    #endregion
}
