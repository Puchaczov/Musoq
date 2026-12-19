using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class ComparisonGroupingKeyTests : BasicEntityTestBase
{
    private const string Input = " from values {(x: 1), (x: null), (x: 2), (x: null), (x: 1)} v";

    [TestMethod]
    [DataRow("param(p:int=0,P:int=1)")]
    [DataRow("let p:int=0; let P:int=1;")]
    public void GroupByAllShouldKeepCaseSensitiveParameterAndVariableKeys(string declarations)
    {
        var sql = declarations + " select N+$p,N+$P from values {(N:1)} v group by all";
        AssertQueryRows(sql, [1, 2]);
    }

    [TestMethod]
    [DataRow("select Dictionary['A'],Dictionary['a'] from #A.Entities() group by all")]
    [DataRow("select b.Dictionary['A'],b.Dictionary['a'] from #A.Entities() b group by all")]
    [DataRow("select Dictionary['A'],Dictionary['a'] from #A.Entities() group by 1,2")]
    public void InferredGroupingKeysShouldPreserveDictionaryKeyCase(string sql)
    {
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource(new BasicEntity("Ada")));
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["B", null]);
    }

    [TestMethod]
    public void InferredComparisonKeysShouldKeepNullsAndCountDuplicateRows()
    {
        const string sql = """
            param(k:string='a',K:string='A')
            select S=$k as L,S=$K as U,Count(*) as C
            from values {(S:'a'),(S:'A'),(S:'A'),(S:null)} v group by all
            """;
        AssertQueryRows(sql, [true, false, 1L], [false, true, 2L], [null, null, 1L]);
    }

    [TestMethod]
    public void DistinctComparison_ShouldRetainTrueFalseAndUnknown()
    {
        using var query = CreateAndRunVirtualMachine(
            "select distinct x = 1 as Matches" + Input,
            new Dictionary<string, IEnumerable<BasicEntity>>()
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Matches", typeof(bool?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [true], [false], [null]);
    }

    [TestMethod]
    public void CompositeDistinctComparison_ShouldRetainTheMatchingTupleForEachValue()
    {
        using var query = CreateAndRunVirtualMachine(
            "select distinct x as Value, x = 1 as Matches" + Input,
            new Dictionary<string, IEnumerable<BasicEntity>>()
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Value", typeof(int?)), ("Matches", typeof(bool?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, true], [2, false], [null, null]);
    }

    [TestMethod]
    public void GroupByComparison_ShouldCountUnknownAsItsOwnGroup()
    {
        using var query = CreateAndRunVirtualMachine(
            "select x = 1 as Matches, Count(*) as N" + Input + " group by x = 1",
            new Dictionary<string, IEnumerable<BasicEntity>>()
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Matches", typeof(bool?)), ("N", typeof(long)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [true, 2L], [false, 1L], [null, 2L]);
    }
}
