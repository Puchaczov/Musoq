using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class ComprehensiveJoinTests : BasicEntityTestBase
{
    private CompiledQuery CreateAndRunVirtualMachine(
        string script,
        IDictionary<string, IEnumerable<BasicEntity>> sources,
        CompilationOptions options
    )
    {
        return InstanceCreator.CompileForExecution(
            script,
            Guid.NewGuid().ToString(),
            new BasicSchemaProvider<BasicEntity>(sources),
            LoggerResolver,
            options
        );
    }

    [TestMethod]
    public void InnerJoin_Equi_ShouldMatch()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Id = b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Id = 1 }, new BasicEntity { Name = "A2", Id = 2 }] },
            { "#B", [new BasicEntity { Name = "B1", Id = 1 }, new BasicEntity { Name = "B3", Id = 3 }] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_Greater_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Population > b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 50 }, new BasicEntity { Name = "B2", Population = 150 }]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A2", "B1"], ["A2", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_Less_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Population < b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 50 }, new BasicEntity { Name = "B2", Population = 150 }]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_GreaterOrEqual_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Population >= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 100 }] },
            {
                "#B",
                [
                    new BasicEntity { Name = "B1", Population = 50 },
                    new BasicEntity { Name = "B2", Population = 100 },
                    new BasicEntity { Name = "B3", Population = 150 },
                ]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A1", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_LessOrEqual_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Population <= b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Population = 100 }] },
            {
                "#B",
                [
                    new BasicEntity { Name = "B1", Population = 50 },
                    new BasicEntity { Name = "B2", Population = 100 },
                    new BasicEntity { Name = "B3", Population = 150 },
                ]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B2"], ["A1", "B3"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_ReversedOperands_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    b.Name\n"
            + "from #A.entities() a\n"
            + "inner join #B.entities() b on b.Population < a.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 50 }, new BasicEntity { Name = "B2", Population = 150 }]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A2", "B1"], ["A2", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_ConstantOffset_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select\n"
            + "    a.Name,\n"
            + "    b.Name\n"
            + "from #A.entities() a\n"
            + "inner join #B.entities() b on a.Population > b.Population + 25"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A1", Population = 100 }, new BasicEntity { Name = "A2", Population = 200 }]
            },
            {
                "#B",
                [new BasicEntity { Name = "B1", Population = 50 }, new BasicEntity { Name = "B2", Population = 150 }]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A2", "B1"], ["A2", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_Mixed_EquiAndNonEqui_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Id = b.Id AND a.Population > b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Id = 1,
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Id = 2,
                        Population = 200,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Id = 1,
                        Population = 50,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Id = 2,
                        Population = 250,
                    },
                ]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"]);
    }

    [TestMethod]
    public void LeftJoin_ShouldReturnNullsForMissingRight()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "left join #B.entities() b on a.Id = b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Id = 1 }, new BasicEntity { Name = "A2", Id = 2 }] },
            { "#B", [new BasicEntity { Name = "B1", Id = 1 }] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A2", null]);
    }

    [TestMethod]
    public void RightJoin_ShouldReturnNullsForMissingLeft()
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "right join #B.entities() b on a.Id = b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Id = 1 }] },
            { "#B", [new BasicEntity { Name = "B1", Id = 1 }, new BasicEntity { Name = "B2", Id = 2 }] },
        };

        var vm = CreateAndRunVirtualMachine(query, sources, new CompilationOptions());
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], [null, "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_NonEqui_NotEqual_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Id <> b.Id"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            { "#A", [new BasicEntity { Name = "A1", Id = 1 }, new BasicEntity { Name = "A2", Id = 2 }] },
            { "#B", [new BasicEntity { Name = "B1", Id = 1 }, new BasicEntity { Name = "B2", Id = 2 }] },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B2"], ["A2", "B1"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_OrCondition_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Id = b.Id OR a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Id = 1,
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Id = 2,
                        Population = 200,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Id = 1,
                        Population = 999,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Id = 999,
                        Population = 200,
                    },
                    new BasicEntity
                    {
                        Name = "B3",
                        Id = 3,
                        Population = 300,
                    },
                ]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["A2", "B2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void InnerJoin_ComplexAndOr_ShouldMatch(bool useSortMergeJoin)
    {
        var query = (
            "\n"
            + "select \n"
            + "    a.Name, \n"
            + "    b.Name \n"
            + "from #A.entities() a \n"
            + "inner join #B.entities() b on a.Id = b.Id AND (a.Population > b.Population OR a.Name = b.Name)"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Id = 1,
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Id = 2,
                        Population = 200,
                    },
                    new BasicEntity
                    {
                        Name = "SameName",
                        Id = 3,
                        Population = 10,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Id = 1,
                        Population = 50,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Id = 2,
                        Population = 250,
                    },
                    new BasicEntity
                    {
                        Name = "SameName",
                        Id = 3,
                        Population = 50,
                    },
                ]
            },
        };

        var options = new CompilationOptions(useSortMergeJoin: useSortMergeJoin);
        var vm = CreateAndRunVirtualMachine(query, sources, options);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1", "B1"], ["SameName", "SameName"]);
    }
}
