using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class ConstantFoldingTests
{
    [TestMethod]
    [DataRow("double", "9007199254740992l", "double", "9007199254740994l", "<", true)]
    [DataRow("float", "10000000", "float", "10000001", "=", false)]
    [DataRow("float", "16777216", "int", "16777217", "=", true)]
    public void LetComparisonShouldUseThePromotedFloatingPointPrecision(
        string leftType,
        string left,
        string rightType,
        string right,
        string operation,
        bool expected
    )
    {
        var sql =
            $"let a: {leftType} = {left}; let b: {rightType} = {right}; let e: bool = $a {operation} $b; "
            + $"select $e as E,$a {operation} $b as RuntimeValue from values {{(I:1)}} v";
        using var compiled = CreateAndRunVirtualMachine(sql, SingleEntitySource);
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, [expected, expected]);
    }
}
