using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class ScriptParameterExecutionTests
{
    [TestMethod]
    [DataRow("param(t:string? = null)", null)]
    [DataRow("param(t:string? = 'ab')", "ab")]
    [DataRow("let t:string? = null;", null)]
    public void NullableStringDeclarationShouldPreserveItsValueAndColumnType(string declaration, string? expected)
    {
        var sql = declaration + " select $t as T from values {(D:1)} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateEnvironmentVariableSources());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("T", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [expected]);
    }

    [TestMethod]
    public void StringParameterIndexShouldReadTheSnapshotForEachExecution()
    {
        const string sql = "param(t:string='ab',p:int=1) select $t[$p] as C from values {(D:1)} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateEnvironmentVariableSources());
        using var first = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(first, ("C", typeof(char)));
        TableMaterializationTestHelper.AssertRowsUnordered(first, ['b']);

        compiled.TypedParameters.Set("t", "");
        compiled.TypedParameters.Set("p", -1);
        using var empty = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(empty, ['\0']);

        compiled.TypedParameters.Set("t", "cat");
        using var last = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(last, ['t']);
    }

    [TestMethod]
    public void StringLetShouldUseCharacterIndexing()
    {
        const string sql = "let t:string='ab'; select $t[1] as C from values {(D:1)} v";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateEnvironmentVariableSources());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, ['b']);
    }
}
