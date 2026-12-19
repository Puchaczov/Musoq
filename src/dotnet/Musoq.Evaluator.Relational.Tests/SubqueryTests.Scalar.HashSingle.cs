using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime.Exceptions;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    public void WhenCorrelatedScalarSubquery_DisablesGeneralHashJoins_ShouldStillUseHashSingle()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT c.City FROM #C.entities() c\n"
            + "                WHERE c.Country = a.Country\n"
            + "            ) AS MatchCity\n"
            + "            FROM #A.entities() a"
        );
        var options = new CompilationOptions(
            useHashJoin: false,
            useSortMergeJoin: false,
            usePrimitiveTypeValidation: false
        );

        var table = CreateAndRunVirtualMachine(query, CreateScalarSources(), options)
            .RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["WARSAW", "KRAKOW"],
            new object?[] { "BERLIN", null },
            ["PARIS", "PARIS"]
        );
    }

    [TestMethod]
    public void WhenCorrelatedScalarSubquery_HasDuplicateRowsForUnprobedKey_ShouldNotThrow()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT c.City FROM #C.entities() c\n"
            + "                WHERE c.Country = a.Country\n"
            + "            ) AS MatchCity\n"
            + "            FROM #A.entities() a"
        );
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity("WARSAW", "POLAND", 500)],
            ["#C"] =
            [
                new BasicEntity("KRAKOW", "POLAND", 10),
                new BasicEntity("PARIS", "FRANCE", 20),
                new BasicEntity("LYON", "FRANCE", 30),
            ],
        };

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, ["WARSAW", "KRAKOW"]);
    }

    [TestMethod]
    public void WhenCorrelatedScalarSubquery_HasDuplicateRowsForProbedKey_ShouldThrowAtProbe()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT c.City FROM #C.entities() c\n"
            + "                WHERE c.Country = a.Country\n"
            + "            ) AS MatchCity\n"
            + "            FROM #A.entities() a"
        );
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity("PARIS", "FRANCE", 300)],
            ["#C"] = [new BasicEntity("PARIS", "FRANCE", 20), new BasicEntity("LYON", "FRANCE", 30)],
        };
        var vm = CreateAndRunVirtualMachine(query, sources);

        var exception = Assert.Throws<QueryExecutionException>(() =>
            _ = vm.RunTable(TestContext.CancellationToken).Count
        );

        AssertRuntimeError(exception, DiagnosticCode.MQ7016_ScalarSubqueryCardinalityViolation);
    }
}
