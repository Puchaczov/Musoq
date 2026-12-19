using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Schema.DataSources;
using Musoq.Tests.Common.Schema;

namespace Musoq.Converter.Tests;

public partial class QueryInspectionTests
{
    [TestMethod]
    public void CompileForInspection_WhenSourceRowsHaveDeclaredIndexes_ShouldUseNativeMaterialization()
    {
        var result = Inspect(
            "select p.Name, p.Age, p.[Address.City] from #positional.all() p",
            CreatePositionalRowsSchemaProvider()
        );

        AssertUsesExecutionBackend(result);
        AssertExecutionPlanContains("Age: int? <- field Field0", result.ExecutionPlanText);
        AssertExecutionPlanContains("Name: string <- field Field1", result.ExecutionPlanText);
        AssertExecutionPlanContains("Address.City: string <- field Field2", result.ExecutionPlanText);
        AssertNativeSourceOrdinal(0, result.GeneratedCSharpCode);
        AssertNativeSourceOrdinal(2, result.GeneratedCSharpCode);
        AssertNativeSourceOrdinal(3, result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("ExpandoAdapter", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("GeneratedDictionaryAccess", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("GetColumnValue", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("GetProperty(", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("GetNestedValue", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("System.Reflection", result.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("NestedPositionalAccess", result.GeneratedCSharpCode);
    }

    [TestMethod]
    public void CompileForExecution_WhenSourceRowsHaveDeclaredIndexes_ShouldReadSchemaIndexes()
    {
        var compiled = CompileForExecution(
            "select p.Name, p.Age, p.Department, p.[Address.City] from #positional.all() p",
            CreatePositionalRowsSchemaProvider()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("Ada", table[0].ReadValue(0));
        Assert.AreEqual(37, table[0].ReadValue(1));
        Assert.AreEqual("Engineering", table[0].ReadValue(2));
        Assert.AreEqual("London", table[0].ReadValue(3));
        Assert.IsNull(table[2].ReadValue(1));
        Assert.AreEqual("Berlin", table[2].ReadValue(3));
    }

    [TestMethod]
    public void CompileForExecution_WhenIndexedPayloadIsTraversed_ShouldUseItsConcreteNativeField()
    {
        var provider = new PositionalRowsSchemaProvider(
            [new SchemaColumn("Address", 0, typeof(AddressCell))],
            [
                [new AddressCell("London")],
            ]
        );
        using var nestedCompiled = CompileForExecution("select p.Address.City from #positional.all() p", provider);
        var diagnostics = InstanceCreator.CompileWithDiagnostics(
            "select p.Address.City from #positional.all() p",
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );
        Assert.IsFalse(
            diagnostics.HasErrors,
            string.Join(Environment.NewLine, diagnostics.Errors.Select(error => error.Message))
        );
        var inspection = Inspect("select p.Address.City from #positional.all() p", provider);

        AssertNativeSourceOrdinal(0, inspection.GeneratedCSharpCode);
        AssertGeneratedCSharpContains("City", inspection.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("[1]", inspection.GeneratedCSharpCode);

        using var table = nestedCompiled.RunTable();

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("London", table[0].ReadValue(0));
    }

    [TestMethod]
    public void CompileForExecution_WhenPositionalColumnNameContainsSymbols_ShouldTreatItAsOpaque()
    {
        var result = Inspect("select p.[%$@%T@sas$@#$] from #positional.all() p", CreatePositionalRowsSchemaProvider());

        AssertNativeSourceOrdinal(4, result.GeneratedCSharpCode);

        var table = CompileForExecution(
                "select p.[%$@%T@sas$@#$] from #positional.all() p",
                CreatePositionalRowsSchemaProvider()
            )
            .RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("symbolic-1", table[0].ReadValue(0));
        Assert.AreEqual("symbolic-3", table[2].ReadValue(0));
    }

    [TestMethod]
    public void CompileForExecution_WhenPositionalSourceFeedsCte_ShouldPreserveLiteralAndTypedValues()
    {
        var compiled = CompileForExecution(
            (
                "with people as (\n"
                + "    select p.Name, p.Age, p.[Address.City]\n"
                + "    from #positional.all() p\n"
                + "    where p.Age >= 30\n"
                + ")\n"
                + "select people.Name, people.[Address.City]\n"
                + "from people\n"
                + "order by people.Name"
            ),
            CreatePositionalRowsSchemaProvider()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual("Ada", table[0].ReadValue(0));
        Assert.AreEqual("London", table[0].ReadValue(1));
    }

    [TestMethod]
    public void CompileForExecution_WhenSelectingAllPositionalColumns_ShouldReadEveryIndex()
    {
        const string query = "select * from #positional.all() entity";
        var provider = CreateKeyValuePositionalRowsSchemaProvider();
        var inspection = Inspect(query, provider);

        var table = CompileForExecution(query, provider).RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("first", table[0].ReadValue(0));
        Assert.AreEqual("current-first", table[0].ReadValue(1));
        AssertNativeSourceOrdinal(0, inspection.GeneratedCSharpCode);
        AssertNativeSourceOrdinal(1, inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void CompileForExecution_WhenCteProjectsEveryPositionalColumn_ShouldPreserveEveryIndex()
    {
        const string query =
            "with state as (select entity.Key, entity.Value from #positional.all() entity) select state.Key, state.Value from state";
        var provider = CreateKeyValuePositionalRowsSchemaProvider();
        var inspection = Inspect(query, provider);

        var table = CompileForExecution(query, provider).RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("first", table[0].ReadValue(0));
        Assert.AreEqual("current-first", table[0].ReadValue(1));
        AssertNativeSourceOrdinal(0, inspection.GeneratedCSharpCode);
        AssertNativeSourceOrdinal(1, inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void CompileForExecution_WhenPositionalSourcesFeedExcept_ShouldUseIndexedSetKeys()
    {
        const string query =
            "select current.Key from #positional.all() current except select previous.Key from #positional.all() previous";
        var provider = CreateKeyValuePositionalRowsSchemaProvider();
        var inspection = Inspect(query, provider);

        var table = CompileForExecution(query, provider).RunTable();

        Assert.AreEqual(0, table.Count);
        AssertNativeSourceOrdinal(0, inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void CompileForExecution_WhenSelectAllPositionalSourceFeedsCteAndExcept_ShouldPreserveIndexedAccess()
    {
        const string query = (
            "with state as (\n"
            + "    select *\n"
            + "    from #positional.all() entity\n"
            + ")\n"
            + "select current.Key\n"
            + "from state current\n"
            + "except\n"
            + "select previous.Key\n"
            + "from #positional.all() previous"
        );
        var provider = new PositionalRowsSchemaProvider(
            [new SchemaColumn("Key", 0, typeof(string)), new SchemaColumn("Value", 1, typeof(string))],
            [
                ["first", "current-first"],
                ["second", "current-second"],
            ]
        );

        var table = CompileForExecution(query, provider).RunTable();
        var inspection = Inspect(query, provider);

        Assert.AreEqual(0, table.Count);
        AssertNativeSourceOrdinal(0, inspection.GeneratedCSharpCode);
        AssertGeneratedCSharpDoesNotContain("entity[1]", inspection.GeneratedCSharpCode);
        AssertNativeSourceAliasesDoNotUseErasedIndexes(inspection.GeneratedCSharpCode, "entity", "previous");
    }

    [TestMethod]
    public void CompileForExecution_WhenPositionalSourceIsGrouped_ShouldAggregateDirectReads()
    {
        var compiled = CompileForExecution(
            "select p.Department, Count(p.Name) as People from #positional.all() p group by p.Department order by p.Department",
            CreatePositionalRowsSchemaProvider()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("Engineering", table[0].ReadValue(0));
        Assert.AreEqual(1L, table[0].ReadValue(1));
        Assert.AreEqual("Research", table[1].ReadValue(0));
        Assert.AreEqual(2L, table[1].ReadValue(1));
    }

    [TestMethod]
    public void CompileForExecution_WhenTwoPositionalSourcesAreJoined_ShouldUseBothIndexContracts()
    {
        var compiled = CompileForExecution(
            "select p.Name, q.[Address.City] from #positional.all() p inner join #positional.all() q on p.Age = q.Age order by p.Name",
            CreatePositionalRowsSchemaProvider()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("Ada", table[0].ReadValue(0));
        Assert.AreEqual("London", table[0].ReadValue(1));
        Assert.AreEqual("Bea", table[1].ReadValue(0));
        Assert.AreEqual("Paris", table[1].ReadValue(1));
    }

    [TestMethod]
    public void CompileForExecution_WhenSamePositionalQueryIsCompiledTwice_ShouldRemainStable()
    {
        const string query = "select p.Name, p.Age from #positional.all() p where p.Name like 'A%'";
        var provider = CreatePositionalRowsSchemaProvider();

        for (var iteration = 0; iteration < 2; iteration++)
        {
            var compiled = CompileForExecution(query, provider);
            var table = compiled.RunTable();

            Assert.AreEqual(1, table.Count);
            Assert.AreEqual("Ada", table[0].ReadValue(0));
            Assert.AreEqual(37, table[0].ReadValue(1));
        }
    }

    private static void AssertNativeSourceOrdinal(int sourceIndex, string code)
    {
        var pattern = $@"new QueryRowField\(\d+, {sourceIndex},";
        Assert.IsTrue(
            System.Text.RegularExpressions.Regex.IsMatch(code, pattern),
            $"Expected native field metadata for source ordinal {sourceIndex}."
        );
        Assert.Contains("IQueryRowMaterializer<", code);
    }

    private static void AssertNativeSourceAliasesDoNotUseErasedIndexes(string code, params string[] aliases)
    {
        foreach (var alias in aliases)
            Assert.IsFalse(
                System.Text.RegularExpressions.Regex.IsMatch(
                    code,
                    $@"\b{System.Text.RegularExpressions.Regex.Escape(alias)}\s*\["
                )
            );
    }

    private static PositionalRowsSchemaProvider CreatePositionalRowsSchemaProvider()
    {
        return new PositionalRowsSchemaProvider(
            [
                new SchemaColumn("Name", 2, typeof(string)),
                new SchemaColumn("Age", 0, typeof(int?)),
                new SchemaColumn("Department", 1, typeof(string)),
                new SchemaColumn("Address.City", 3, typeof(string)),
                new SchemaColumn("%$@%T@sas$@#$", 4, typeof(string)),
            ],
            [
                [37, "Engineering", "Ada", "London", "symbolic-1"],
                [29, "Research", "Bea", "Paris", "symbolic-2"],
                [null!, "Research", "Cid", "Berlin", "symbolic-3"],
            ]
        );
    }

    private static PositionalRowsSchemaProvider CreateKeyValuePositionalRowsSchemaProvider()
    {
        return new PositionalRowsSchemaProvider(
            [new SchemaColumn("Key", 0, typeof(string)), new SchemaColumn("Value", 1, typeof(string))],
            [
                ["first", "current-first"],
                ["second", "current-second"],
            ]
        );
    }

    public sealed class AddressCell(string city)
    {
        public string City { get; } = city;
    }
}
