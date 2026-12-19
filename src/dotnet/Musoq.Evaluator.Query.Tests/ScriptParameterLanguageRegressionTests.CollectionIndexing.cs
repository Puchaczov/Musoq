using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Converter.Exceptions;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

public partial class ScriptParameterLanguageRegressionTests
{
    [TestMethod]
    [DataRow("param(xs:int[]=array {7,9})", 9, 0)]
    [DataRow("param(xs:int?[]=array {7,null})", null, null)]
    [DataRow("param(xs:int[]?=null)", 0, 0)]
    [DataRow("let xs:int[]=array {7,9};", 9, 0)]
    public void ProjectedCollectionShouldUseItsMaterializedStorageWhenIndexed(
        string declaration,
        int? last,
        int? missing
    )
    {
        var sql =
            declaration
            + "\nwith q as (select v.I,$xs as Arr from values {(I:-1),(I:-1),(I:5)} v) "
            + "select q.Arr[q.I] from q";
        using var compiled = CompileCollectionIndex(sql);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [last], [last], [missing]);
    }

    [TestMethod]
    [DataRow("union all", false)]
    [DataRow("except (I)", true)]
    public void SetResultShouldReadACollectionParameterThroughItsConcreteColumnType(string operation, bool leftOnly)
    {
        var sql =
            "param(xs:int[]=array {7},ys:int[]=array {9})\nwith joined as ("
            + "select v.I,$xs as Arr from values {(I:1),(I:1)} v "
            + operation
            + " select w.I,$ys as Arr from values {(I:2)} w) select q.Arr[0] from joined q";
        using var compiled = CompileCollectionIndex(sql);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        if (leftOnly)
            TableMaterializationTestHelper.AssertRowsUnordered(table, [7], [7]);
        else
            TableMaterializationTestHelper.AssertRowsUnordered(table, [7], [7], [9]);
    }

    [TestMethod]
    [DataRow(0, 7)]
    [DataRow(1, 9)]
    [DataRow(-1, 9)]
    [DataRow(-5, 9)]
    [DataRow(2, null)]
    public void CollectionParameterIndex_ShouldPreserveExistingBounds(int index, int? expected)
    {
        const string query =
            "param(values: int?[], position: int) select $values[$position] as Selected from #specstressnative.rows()";
        using var compiled = CompileCollectionIndex(query);
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            compiled.TypedParameters,
            compiled.ParameterDefinitions,
            "values",
            new List<int?> { 7, 9 }.AsReadOnly()
        );
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            compiled.TypedParameters,
            compiled.ParameterDefinitions,
            "position",
            index
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Selected", typeof(int?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, [expected]);
    }

    [TestMethod]
    public void EmptyNonnullableCollectionIndex_ShouldReturnElementDefault()
    {
        using var compiled = CompileCollectionIndex(
            "param(values: int[]) select $values[0] as Selected from #specstressnative.rows()"
        );
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            compiled.TypedParameters,
            compiled.ParameterDefinitions,
            "values",
            new List<int>()
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Selected", typeof(int)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, [0]);
    }

    [TestMethod]
    public void NullCollectionIndex_ShouldReturnNullableElementDefault()
    {
        using var compiled = CompileCollectionIndex(
            "param(values: int?[]? = null) select $values[0] as Selected from #specstressnative.rows()"
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Selected", typeof(int?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { null });
    }

    [TestMethod]
    public void CollectionLetIndex_ShouldRetainDeclaredElementType()
    {
        using var compiled = CompileCollectionIndex(
            "let values: int?[] = array { 7, null }; select $values[0] as Selected from #specstressnative.rows()"
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Selected", typeof(int?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, [7]);
    }

    [TestMethod]
    [DataRow(
        "param(value: int) select $value[0] as Selected from #specstressnative.rows()",
        DiagnosticCode.MQ3018_NoIndexer
    )]
    [DataRow(
        "param(value: int[]) select $value['first'] as Selected from #specstressnative.rows()",
        DiagnosticCode.MQ3005_TypeMismatch
    )]
    public void InvalidParameterIndex_ShouldDistinguishTheReceiverAndIndex(string query, DiagnosticCode code)
    {
        var exception = Assert.Throws<MusoqQueryException>(() => CompileCollectionIndex(query));
        Assert.AreEqual(code, exception.PrimaryEnvelope.Code);
    }

    [TestMethod]
    [DataRow("param(xs:int?[]=array {7,null,7})")]
    [DataRow("let xs:int?[]=array {7,null,7}")]
    public void ForwardedArrayShouldRetainItsElementValuesAndOrdinals(string declaration)
    {
        var query =
            declaration
            + "\nwith q as (select v.K,$xs as Arr from values {(K:1),(K:1),(K:2)} v),"
            + "p as (select q.* from q) select l.K,v.Value,v.Ordinal from p l cross apply l.Arr v with ordinality";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [1, 7, 0],
            [1, null, 1],
            [1, 7, 2],
            [1, 7, 0],
            [1, null, 1],
            [1, 7, 2],
            [2, 7, 0],
            [2, null, 1],
            [2, 7, 2]
        );
    }

    [TestMethod]
    [DataRow("array {3,null,3}", "$xs", 3, 7)]
    [DataRow("$xs", "array {3,null,3}", 7, 3)]
    [DataRow("$xs", "$xs", 7, 7)]
    public void UnionAllShouldAcceptAnArrayLiteralWithTheSameElementTypeAsAParameter(
        string left,
        string right,
        int first,
        int last
    )
    {
        var query =
            "param(xs:int?[]=array {7,null,7})\nwith q as (select v.K,"
            + left
            + " as A from values {(K:1),(K:1)} v union all select w.K,"
            + right
            + " as A from values {(K:2)} w) select q.K,q.A[0],q.A[1] from q";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, first, null], [1, first, null], [2, last, null]);
    }

    [TestMethod]
    [DataRow("null", "array {3,null,3}", null, 3)]
    [DataRow("array {3,null,3}", "null", 3, null)]
    [DataRow("null", "$xs", null, 7)]
    public void UnionAllShouldTypeANullFromTheOtherCollectionOperand(string left, string right, int? first, int? last)
    {
        var query =
            "param(xs:int?[]=array {7,null,7})\nwith q as (select v.K,"
            + left
            + " as A from values {(K:1),(K:1),(K:2)} v union all select w.K,"
            + right
            + " as A from values {(K:2),(K:3),(K:3)} w) select q.K,q.A[0] from q";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [1, first],
            [1, first],
            [2, first],
            [2, last],
            [3, last],
            [3, last]
        );
    }

    [TestMethod]
    [DataRow("case when v.K=0 then array {3,null,3} else $xs end", 3, 7)]
    [DataRow("case when v.K=0 then $xs else $xs end", 7, 7)]
    [DataRow("array {3,null,3} ?? array {7,null,7}", 3, 3)]
    [DataRow("$xs ?? array {3,null,3}", 7, 7)]
    public void ConditionalCollectionShouldRetainTheChosenElements(string choice, int first, int other)
    {
        var query =
            "param(xs:int?[]=array {7,null,7})\nwith q as (select v.K,"
            + choice
            + " as A from values {(K:0),(K:1),(K:1),(K:null)} v) select q.K,q.A[0],q.A[1] from q";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [0, first, null],
            [1, other, null],
            [1, other, null],
            [null, other, null]
        );
    }

    [TestMethod]
    [DataRow("left", false)]
    [DataRow("full", true)]
    public void NullExtendedRowsShouldForwardTheCollectionFromThePresentInput(string join, bool full)
    {
        var query =
            "param(ys:int?[]=array {9,null})\nwith q as (select v.K,$ys as Other "
            + "from values {(K:1),(K:1),(K:2)} v),p as (select q.K,q.Other as Other,t.K as R from q "
            + join
            + " join values {(K:1),(K:1),(K:3)} t on q.K=t.K) select p.K,p.R,p.Other[0] from p";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        List<object?[]> expected =
        [
            [1, 1, 9],
            [1, 1, 9],
            [1, 1, 9],
            [1, 1, 9],
            [2, null, 9],
        ];
        if (full)
            expected.Add([null, 3, null]);
        TableMaterializationTestHelper.AssertRowsUnordered(result, expected.ToArray());
    }

    [TestMethod]
    [DataRow("outer", true)]
    [DataRow("cross", false)]
    public void ChainedApplyShouldRetainACollectionWhenTheFirstInputIsEmpty(string apply, bool preserves)
    {
        var query =
            "params(xs:int?[]?=null,ys:int?[]=array {9,null})\n"
            + "with q as (select v.K,$xs as Arr,$ys as Other from values {(K:1),(K:1),(K:2)} v) "
            + "select q.K,v.Ordinal,w.Value from q "
            + apply
            + " apply q.Arr v with ordinality cross apply q.Other w";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        if (preserves)
            TableMaterializationTestHelper.AssertRowsUnordered(
                result,
                [1, null, 9],
                [1, null, null],
                [1, null, 9],
                [1, null, null],
                [2, null, 9],
                [2, null, null]
            );
        else
            Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    [DataRow("param(xs:int?[]=array {7,null,7})")]
    [DataRow("let xs:int?[]=array {7,null,7}")]
    public void RepeatedIndexesShouldReuseTheStoredCollectionType(string declaration)
    {
        var query =
            declaration
            + "\nwith q as (select v.K,$xs as A from values {(K:0),(K:1),(K:1)} v) "
            + "select q.K,q.A[0],q.A[1] from q";
        using var compiled = CompileCollectionIndex(query);
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [0, 7, null], [1, 7, null], [1, 7, null]);
    }

    private CompiledQuery CompileCollectionIndex(string query) =>
        InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            new NativeTableCarrierSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions,
            TestContext.CancellationToken
        );

    [TestMethod]
    [TestProperty("CandidateId", "SPECSTRESS-2026-09-29-P1-0098")]
    [TestProperty("Campaign", "Current 2026-09-29")]
    [TestProperty("Phase", "1")]
    public void Current_P1_0098_NullableCollectionElementsPreserveNull()
    {
        const string query = "param(values: int?[]) select $values[1] as SecondValue from #specstressnative.rows()";
        using var compiled = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            new NativeTableCarrierSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions,
            TestContext.CancellationToken
        );
        Assert.AreEqual(1, compiled.ParameterDefinitions.Count);
        Assert.AreEqual(1, compiled.RequiredParameters.Count);
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            compiled.TypedParameters,
            compiled.ParameterDefinitions,
            "values",
            new int?[] { 7, null }
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("SecondValue", typeof(int?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { null });
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            compiled.TypedParameters,
            compiled.ParameterDefinitions,
            "values",
            new int?[] { 7, 9 }
        );
        using var populated = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(populated, new object?[] { 9 });
    }
}
