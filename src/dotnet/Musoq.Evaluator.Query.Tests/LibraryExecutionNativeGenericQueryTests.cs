using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Parser.Diagnostics;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using static Musoq.Evaluator.Tests.LibraryExecutionNativeGenericQueryTestsFixtures;
using GenericLibrary = Musoq.Evaluator.Tests.LibraryExecutionNativeGenericQueryTestsFixtures.GenericLibrary;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed partial class LibraryExecutionNativeGenericQueryTests : GenericEntityTestBase
{
    [TestMethod]
    [DataRow("PairOnly(Pair)", 1)]
    [DataRow("PairOnly(OptionalPair)", 0)]
    [DataRow("ChoosePair(Pair)", 1)]
    [DataRow("ChoosePair(OptionalPair)", 0)]
    public void NullableGenericStructParameter_ShouldAcceptBothArgumentForms(string expression, int secondResult)
    {
        var pair = new KeyValuePair<int, int>(4, 7);
        var sql = $"select {expression} as Result from #schema.first()";
        using var query = CreateAndRunVirtualMachine<PairInput, GenericLibrary>(
            sql,
            [new(pair, pair), new(pair, null)]
        );
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1], [secondResult]);
    }

    [TestMethod]
    [DataRow("NativeLength($items)")]
    [DataRow("NativeLength(NativeEcho($items))")]
    [DataRow("StructElements($items)")]
    [DataRow("StructElements(NativeEcho($items))")]
    [DataRow("UnmanagedElements($items)")]
    [DataRow("ConstructorElements($items)")]
    public void NestedGeneratedArguments_ShouldBindConcreteCollectionElement(string expression)
    {
        var sql = $"param(items: (Value: int)[]) select {expression} as Length from #schema.first()";
        using var query = CreateAndRunVirtualMachine<Input, GenericLibrary>(sql, [new(1)]);
        using var document = System.Text.Json.JsonDocument.Parse("[{\"Value\":1},{\"Value\":2}]");
        query.TypedParameters.SetJson("items", document.RootElement);
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Length", typeof(int)));
        var rows = table.Select(row => row.GetValue<int>(0)).ToArray();
        CollectionAssert.AreEqual(new[] { 2 }, rows);
    }

    [TestMethod]
    public void GenericConstraintFailure_ShouldReportCallableDiagnosticBeforeExecution()
    {
        const string sql = "select NeedsStruct(Label) as Value from #schema.first()";
        var error = Assert.Throws<MusoqQueryException>(() =>
            CreateAndRunVirtualMachine<Input, GenericLibrary>(sql, [new(1)])
        );
        Assert.AreEqual(DiagnosticCode.MQ3088_NoMatchingCallableOverload, error.PrimaryEnvelope.Code);
    }

    [TestMethod]
    [DataRow("1::uint")]
    [DataRow("Position::long")]
    public void GenericConstraint_ShouldAcceptStrictCastOfKnownValue(string expression)
    {
        var sql = $"select NeedsStruct({expression}) as Value from #schema.first()";
        using var query = CreateAndRunVirtualMachine<Input, GenericLibrary>(sql, [new(1)]);
        using var table = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [1]);
    }

    [TestMethod]
    [DataRow("null::long")]
    [DataRow("OptionalPosition")]
    [DataRow("OptionalPosition::long")]
    public void GenericConstraint_ShouldRejectNullableValues(string expression)
    {
        var sql = $"select NeedsStruct({expression}) as Value from #schema.first()";
        var error = Assert.Throws<MusoqQueryException>(() =>
            CreateAndRunVirtualMachine<OptionalInput, GenericLibrary>(sql, [new(1)])
        );
        Assert.AreEqual(DiagnosticCode.MQ3088_NoMatchingCallableOverload, error.PrimaryEnvelope.Code);
    }

    public sealed record OptionalInput(int? OptionalPosition);

    [TestMethod]
    public void GeneratedRecordConstraintFailure_ShouldReportCallableDiagnosticBeforeRendering()
    {
        const string sql =
            "param(items: (Value: int)[]) select ReferenceElements($items) as Length from #schema.first()";
        var error = Assert.Throws<MusoqQueryException>(() =>
            CreateAndRunVirtualMachine<Input, GenericLibrary>(sql, [new(1)])
        );
        Assert.AreEqual(DiagnosticCode.MQ3088_NoMatchingCallableOverload, error.PrimaryEnvelope.Code);
        Assert.Contains("generated record carrier is a value type", error.Message);
    }

    [TestMethod]
    [DataRow("NativeEcho", false)]
    [DataRow("StructEcho", false)]
    [DataRow("StructEcho", true)]
    public void GeneratedGenericResult_ShouldExposeItsConcreteCollectionThroughColumnVisitation(
        string function,
        bool throughCte
    )
    {
        var sql = throughCte
            ? $"param(items: (Value: int)[]) with echoed as (select {function}($items) as Echo from #schema.first()) select e.Echo as Echo from echoed e"
            : $"param(items: (Value: int)[]) select {function}($items) as Echo from #schema.first()";
        using var query = CreateAndRunVirtualMachine<Input, GenericLibrary>(sql, [new(1)]);
        using var document = System.Text.Json.JsonDocument.Parse("[{\"Value\":1},{\"Value\":2}]");
        query.TypedParameters.SetJson("items", document.RootElement);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(1, rows);
        var column = table.Columns.Single();
        Assert.AreEqual("Echo", column.ColumnName);
        Assert.IsNull(Musoq.Schema.ConcreteValueShape.FindUnresolvedMember(column.ColumnType));
        var visitor = new JsonColumnVisitor();
        rows[0].VisitColumns(ref visitor);
        Assert.AreEqual(column.ColumnType, visitor.Type);
        Assert.AreEqual("[{\"Value\":1},{\"Value\":2}]", visitor.Json);
    }
}
