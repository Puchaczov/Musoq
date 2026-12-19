using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Plugins;
using static Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures;

namespace Musoq.Evaluator.Tests;

public sealed partial class LibraryExecutionProviderQueryTests
{
    [TestMethod]
    [DataRow("Map['Zero']")]
    [DataRow("Mutable['zero_key']")]
    public void MissingDictionaryValueShouldRemainDistinctFromStoredZero(string access)
    {
        var stored = new Dictionary<string, int> { ["Zero"] = 0, ["zero_key"] = 0 };
        var empty = new Dictionary<string, int>();
        NumericMapRow[] rows = [new(1, stored, stored), new(2, empty, empty), new(2, empty, empty), new(3, null, null)];
        var select = $"select Id,{access} as V from #schema.first()";
        using var query = CreateAndRunVirtualMachine<NumericMapRow, LibraryBase>(select, rows);
        using var result = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(result, ("Id", typeof(int)), ("V", typeof(int?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 0], [2, null], [2, null], [3, null]);
    }

    [TestMethod]
    public void ZeroComparisonShouldExcludeRowsWithMissingDictionaryKeys()
    {
        var stored = new Dictionary<string, int> { ["Zero"] = 0 };
        var empty = new Dictionary<string, int>();
        NumericMapRow[] rows = [new(1, stored, stored), new(2, empty, empty), new(2, empty, empty)];
        const string sql = "select Id from #schema.first() where Map['Zero']=0";
        using var query = CreateAndRunVirtualMachine<NumericMapRow, LibraryBase>(sql, rows);
        using var result = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(result, [1]);
    }

    [TestMethod]
    public void ReadOnlyDictionaryShouldPreservePunctuationInLiteralKeys()
    {
        const string sql = """
            select ChildrenByName['key_name'].Value,ChildrenByName[r'''A'''].Value,ChildrenByName['a]b'].Value
            from #schema.first()
            """;
        var keys = new Dictionary<string, IndexedChild>
        {
            ["key_name"] = new(7),
            ["'A'"] = new(11),
            ["a]b"] = new(13),
        };
        IndexedParent[] rows = [new(1, null, keys)];
        using var query = CreateAndRunVirtualMachine<IndexedParent, LibraryBase>(sql, rows);
        using var result = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(result, [7, 11, 13]);
    }

    [TestMethod]
    public void TypedIndexedMembers_WhenElementsAreMissing_ShouldPreserveNativeDefaults()
    {
        const string query = IndexedMembersQuery;
        IndexedParent[] input =
        [
            new(1, [new(3), new(7)], new Dictionary<string, IndexedChild> { ["present"] = new(11) }),
            new(2, null, new Dictionary<string, IndexedChild>()),
        ];
        using var compiled = CreateAndRunVirtualMachine<IndexedParent, LibraryBase>(query, input);
        using var table = compiled.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Position", typeof(int)),
            ("Last", typeof(int)),
            ("Missing", typeof(int)),
            ("Present", typeof(int)),
            ("MissingKey", typeof(int))
        );
        Assert.HasCount(2, rows);
        CollectionAssert.AreEqual(new[] { 1, 2 }, rows.Select(row => row.GetValue<int>(0)).ToArray());
        CollectionAssert.AreEqual(new[] { 7, 0 }, rows.Select(row => row.GetValue<int>(1)).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 0 }, rows.Select(row => row.GetValue<int>(2)).ToArray());
        CollectionAssert.AreEqual(new[] { 11, 0 }, rows.Select(row => row.GetValue<int>(3)).ToArray());
        CollectionAssert.AreEqual(new[] { 0, 0 }, rows.Select(row => row.GetValue<int>(4)).ToArray());
    }
}
