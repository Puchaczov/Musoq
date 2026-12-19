using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Plugins;
using static Musoq.Evaluator.Tests.LibraryExecutionBoundaryQueryTestsFixtures;

namespace Musoq.Evaluator.Tests;

public sealed partial class LibraryExecutionBoundaryQueryTests
{
    private const string RecordCte =
        "with rec as (select t.K,(X:t.V) as P from values {(K:1,V:7),(K:1,V:7),(K:2,V:9)} t)";

    [TestMethod]
    [DataRow("r.*")]
    [DataRow("*")]
    [DataRow("r.K,r.P")]
    public void ForwardingRecordColumnsShouldKeepTheirNamedMembers(string projection)
    {
        var sql = RecordCte + $", q as (select {projection} from rec r) select q.P.X from q";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(sql, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [7], [7], [9]);
    }

    [TestMethod]
    [DataRow("values {(K:1),(K:3)} l inner join rec r")]
    [DataRow("rec r inner join values {(K:1),(K:3)} l")]
    public void EqualityJoinWithRecordPayloadShouldAllowMemberAccessOnEitherSide(string sources)
    {
        var sql = RecordCte + $" select l.K,r.P.X from {sources} on l.K=r.K";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(sql, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 7], [1, 7]);
    }

    [TestMethod]
    [DataRow("param(xs:int?[]=array {7,null,9})")]
    [DataRow("let xs:int?[]=array {7,null,9}")]
    public void IndexingACollectionHeldInARecordShouldUseItsNativeFieldType(string declaration)
    {
        var query =
            declaration
            + "\nwith p as (select (Val:$xs) as P,v.I from values {(I:0),(I:1),(I:1),(I:2),(I:3)} v),"
            + "q as (select p.I,p.P.Val as Arr from p) select q.I,q.Arr[q.I] from q";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(query, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [0, 7], [1, null], [1, null], [2, 9], [3, null]);
    }

    [TestMethod]
    [DataRow("0", 7)]
    [DataRow("-1", 9)]
    [DataRow("0+0", 7)]
    public void LiteralAndComputedIndexesShouldBindTheSameRecordMember(string index, int expected)
    {
        var query =
            "let xs:int?[]=array {7,null,9}\n"
            + "with q as (select (M:$xs) as R,v.I from values {(I:0),(I:1),(I:1)} v) select q.I,q.R.M["
            + index
            + "] from q";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(query, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [0, expected], [1, expected], [1, expected]);
    }

    [TestMethod]
    [DataRow("array {7,null,9}", false, 7, null, 9)]
    [DataRow("array {null,7,9}", false, null, 7, 9)]
    [DataRow("array {7,null,9}", true, 7, null, 9)]
    [DataRow("array {null,7,9}", true, null, 7, 9)]
    [DataRow("array {7,8,9}", true, 7, 8, 9)]
    public void NullableInlineArrayShouldInferItsElementTypeAcrossAllPositions(
        string array,
        bool member,
        int? first,
        int? second,
        int? third
    )
    {
        var projection = member ? "(M:" + array + ")" : array;
        var receiver = member ? "q.P.M" : "q.P";
        var query =
            "with q as (select "
            + projection
            + " as P,v.I from values {(I:0),(I:1),(I:1),(I:2)} v) select q.I,"
            + receiver
            + "[q.I] from q";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(query, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [0, first], [1, second], [1, second], [2, third]);
    }

    [TestMethod]
    public void GuardedOuterJoinRecordMemberShouldBeReadableOnMatchedRows()
    {
        const string sql =
            RecordCte
            + " select l.K,case when r is present then r.P.X else null end "
            + "from values {(K:1),(K:3)} l left join rec r on l.K=r.K";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(sql, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 7], [1, 7], [3, null]);
    }

    [TestMethod]
    public void ForwardingNestedRecordMemberShouldKeepItsConcreteShape()
    {
        const string sql =
            "with rec as (select (D:(X:t.V)) as P from values {(V:7),(V:7),(V:9)} t), "
            + "q as (select r.P.D as D from rec r) select q.D.X from q";
        using var compiled = CreateAndRunVirtualMachine<NativeRecordInput, LibraryBase>(sql, []);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [7], [7], [9]);
    }
}
