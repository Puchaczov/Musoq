using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using static Musoq.Evaluator.Tests.LibraryExecutionNativeVariadicQueryTestsFixtures;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class LibraryExecutionNativeVariadicQueryTests : GenericEntityTestBase
{
    [TestMethod]
    public void NativeVariadicQuery_ShouldBindConcreteSpanAndConsumeExpectedResults()
    {
        using var query = CreateAndRunVirtualMachine<Input, SpanLibrary>(Query, [new(1, 10), new(2, -20)]);
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Position", typeof(int)),
            ("Total", typeof(int)),
            ("Repeated", typeof(string))
        );
        var rows = table.Select(row => (row.GetValue<int>(0), row.GetValue<int>(1), row.GetValue<string>(2))).ToArray();
        CollectionAssert.AreEqual(new[] { (1, 25, "111111"), (2, -5, "222222") }, rows);
    }

    [TestMethod]
    public void LegacyExpandedArrayDeclaration_ShouldReportNativeInvocationDiagnostic()
    {
        const string sql = "select OldArrayTotal(Value, 1) as Total from #schema.first()";
        var error = Assert.Throws<Musoq.Converter.Exceptions.MusoqQueryException>(() =>
            CreateAndRunVirtualMachine<Input, SpanLibrary>(sql, [new(1, 10)])
        );
        Assert.AreEqual(
            Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ3071_SourceContractError,
            error.PrimaryEnvelope.Code
        );
        Assert.Contains("params ReadOnlySpan<T>", error.Message);
    }

    [TestMethod]
    public void NativeGenericSpanConstraint_ShouldRejectIncompatibleSqlArguments()
    {
        const string sql = "select NativeNumberTotal('text', 'other') as Total from #schema.first()";
        var error = Assert.Throws<Musoq.Converter.Exceptions.MusoqQueryException>(() =>
            CreateAndRunVirtualMachine<Input, SpanLibrary>(sql, [new(1, 10)])
        );
        Assert.AreEqual(
            Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ3088_NoMatchingCallableOverload,
            error.PrimaryEnvelope.Code
        );
    }

    [TestMethod]
    public void NativeGenericSpanConstraint_ShouldExecuteClosedNumericArguments()
    {
        const string sql = "select NativeNumberTotal(Value, 1, 2) as Total from #schema.first() order by Position";
        using var query = CreateAndRunVirtualMachine<Input, SpanLibrary>(sql, [new(1, 10), new(2, -20)]);
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Total", typeof(int)));
        CollectionAssert.AreEqual(new[] { 13, -17 }, table.Select(row => row.GetValue<int>(0)).ToArray());
    }

    [TestMethod]
    public void NativeVariadicDiscovery_ShouldExposeSqlArgumentsWithoutSpanStorage()
    {
        using var query = CreateAndRunVirtualMachine<Input, SpanLibrary>("desc functions #schema", [new(1, 10)]);
        using var table = query.RunTable(TestContext.CancellationToken);
        var signatures = table.Select(row => row.GetValue<string>(0)).ToArray();
        Assert.Contains("int NativeTotal(int... values)", signatures);
        Assert.IsFalse(signatures.Any(signature => signature.Contains("ReadOnlySpan", StringComparison.Ordinal)));
    }
}
