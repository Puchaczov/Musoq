using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class ScriptVariableNumericExpressionTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("0.5d = ($z/$z)", false)]
    [DataRow("$a = ($z/$z)", false)]
    [DataRow("($z/$z) <> 0.5d", true)]
    [DataRow("($z/$z) <> $a", true)]
    [DataRow("0.5d > ($z/$z)", false)]
    [DataRow("$a > ($z/$z)", false)]
    [DataRow("($z/$z) between 0.0d and 1.0d", false)]
    [DataRow("($z/$z) between 0 and 1", false)]
    public void FloatingNanInALetComparisonShouldRemainUnordered(string expression, bool expected)
    {
        var sql = $$"""
            let z: double = 0;
            let a: double = 0.5;
            let comparison: bool = {{expression}};
            select $comparison from values {(I:1),(I:1)} v
            """;

        AssertQueryRows(sql, [expected], [expected]);
    }

    [TestMethod]
    [DataRow("7 / 2", "int", 3)]
    [DataRow("-7 / 2", "int", -3)]
    [DataRow("(7 / 2) * 2", "int", 6)]
    [DataRow("8 / 2", "int", 4)]
    [DataRow("1 << 32", "int", 1)]
    [DataRow("8 >> 32", "int", 8)]
    [DataRow("9223372036854775808ul >> 63", "ulong", 1ul)]
    [DataRow("9223372036854775808ul & 1ul", "ulong", 0ul)]
    [DataRow("9223372036854775808ul | 1ul", "ulong", 9223372036854775809ul)]
    public void IntegralInitializerShouldPreserveTheOperatorWidth(string expression, string type, object expected)
    {
        var sql = $"let e: {type} = {expression}; select $e as E from values {{(I:1)}} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [expected]);
    }

    [TestMethod]
    [DataRow("let a: double = 9007199254740994l; let b: double = 9007199254740992l;", "($a - $b) = 2")]
    [DataRow("let a: double = 10000000000000000l;", "($a * $a) > $a")]
    [DataRow("let z: double = 0;", "($z/$z) <> ($z/$z)")]
    [DataRow("let z: double = 0; let one: double = 1;", "($one/$z) > $one")]
    public void FloatingPointInitializerShouldRetainIeeeArithmetic(string declarations, string expression)
    {
        var sql = $"{declarations} let e: bool = {expression}; select $e as E from values {{(I:1)}} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [true]);
    }
}
