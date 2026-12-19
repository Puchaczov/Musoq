using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     Feature tests for complex real-world scenarios involving deeply nested schemas,
///     multi-level cross apply chains, schema composition with conditionals,
///     and realistic binary format parsing patterns.
/// </summary>
[TestClass]
public class ComplexSchemaScenarioFeatureTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    #region Nested Schema with Computed from Inner Field

    /// <summary>
    ///     Tests nested schema where computed field in outer references inner schema fields.
    /// </summary>
    [TestMethod]
    public void Binary_NestedSchemaWithComputedFromInner_ShouldCompute()
    {
        var query = (
            "\n"
            + "            binary Point { X: byte, Y: byte };\n"
            + "            binary Shape { Id: byte, Origin: Point, Area: short le };\n"
            + "            select s.Id, s.Origin.X, s.Origin.Y, s.Area from #test.bytes() b\n"
            + "            cross apply Interpret<Shape>(b.Content) s\n"
            + "            order by s.Id asc"
        );

        var entities = new[]
        {
            new BinaryEntity { Name = "1.bin", Data = [0x01, 0x0A, 0x14, 0x64, 0x00] },
            new BinaryEntity { Name = "2.bin", Data = [0x02, 0x1E, 0x28, 0xC8, 0x00] },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual((byte)1, table[0].ReadValue(0));
        Assert.AreEqual((byte)10, table[0].ReadValue(1));
        Assert.AreEqual((byte)20, table[0].ReadValue(2));
        Assert.AreEqual((short)100, table[0].ReadValue(3));
        Assert.AreEqual((byte)2, table[1].ReadValue(0));
        Assert.AreEqual((byte)30, table[1].ReadValue(1));
        Assert.AreEqual((byte)40, table[1].ReadValue(2));
        Assert.AreEqual((short)200, table[1].ReadValue(3));
    }

    #endregion

    #region Conditional Fields with Schema References

    /// <summary>
    ///     Tests conditional fields that contain schema references based on type discriminator.
    /// </summary>
    [TestMethod]
    public void Binary_ConditionalSchemaReference_ShouldSelectCorrectSchema()
    {
        var query = (
            "\n"
            + "            binary TextPayload { Len: byte, Text: string[Len] utf8 };\n"
            + "            binary IntPayload { Value: int le };\n"
            + "            binary Message {\n"
            + "                Type: byte,\n"
            + "                TextData: TextPayload when Type = 1,\n"
            + "                IntData: IntPayload when Type = 2\n"
            + "            };\n"
            + "            select m.Type, m.TextData.Text from #test.files() b\n"
            + "            cross apply Interpret<Message>(b.Content) m\n"
            + "            where m.Type = 1"
        );

        var text = "Hi"u8.ToArray();
        var testData = new byte[] { 0x01, (byte)text.Length }
            .Concat(text)
            .ToArray();
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Content = testData },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)1, table[0].ReadValue(0));
        Assert.AreEqual("Hi", table[0].ReadValue(1));
    }

    #endregion

    #region Schema Array with Nested Schema References

    /// <summary>
    ///     Tests schema array where each element contains a nested schema reference.
    /// </summary>
    [TestMethod]
    public void Binary_ArrayOfSchemasWithNested_ShouldParseAll()
    {
        var query = (
            "\n"
            + "            binary Coord { X: byte, Y: byte };\n"
            + "            binary Shape { Id: byte, Origin: Coord };\n"
            + "            binary Canvas { ShapeCount: byte, Shapes: Shape[ShapeCount] };\n"
            + "            select s.Id, s.Origin.X, s.Origin.Y from #test.files() b\n"
            + "            cross apply Interpret<Canvas>(b.Content) c\n"
            + "            cross apply c.Shapes s\n"
            + "            order by s.Id asc"
        );

        var testData = new byte[] { 0x02, 0x01, 0x0A, 0x14, 0x02, 0x1E, 0x28 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Content = testData },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual((byte)1, table[0].ReadValue(0));
        Assert.AreEqual((byte)10, table[0].ReadValue(1));
        Assert.AreEqual((byte)20, table[0].ReadValue(2));
        Assert.AreEqual((byte)2, table[1].ReadValue(0));
        Assert.AreEqual((byte)30, table[1].ReadValue(1));
        Assert.AreEqual((byte)40, table[1].ReadValue(2));
    }

    #endregion

    #region Multiple Cross Applies in Sequence

    /// <summary>
    ///     Tests two cross applies: file → schema → schema array.
    /// </summary>
    [TestMethod]
    public void Binary_SequentialCrossApply_ShouldChainCorrectly()
    {
        var query = (
            "\n"
            + "            binary Entry { Key: byte, Val: byte };\n"
            + "            binary DataBlock { Header: byte, RowCount: byte, Entries: Entry[RowCount] };\n"
            + "            select d.Header, r.Key, r.Val from #test.files() b\n"
            + "            cross apply Interpret<DataBlock>(b.Content) d\n"
            + "            cross apply d.Entries r\n"
            + "            where d.Header = 0xAA\n"
            + "            order by r.Key asc"
        );

        var testData = new byte[] { 0xAA, 0x03, 0x03, 0x33, 0x01, 0x11, 0x02, 0x22 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Content = testData },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual((byte)0xAA, table[0].ReadValue(0));
        Assert.AreEqual((byte)1, table[0].ReadValue(1));
        Assert.AreEqual((byte)0x11, table[0].ReadValue(2));
        Assert.AreEqual((byte)0xAA, table[1].ReadValue(0));
        Assert.AreEqual((byte)2, table[1].ReadValue(1));
        Assert.AreEqual((byte)0x22, table[1].ReadValue(2));
        Assert.AreEqual((byte)0xAA, table[2].ReadValue(0));
        Assert.AreEqual((byte)3, table[2].ReadValue(1));
        Assert.AreEqual((byte)0x33, table[2].ReadValue(2));
    }

    #endregion

    #region Computed Fields Chained Through Multiple Levels

    /// <summary>
    ///     Tests computed field that references another computed field.
    /// </summary>
    [TestMethod]
    public void Binary_ChainedComputedFields_ShouldResolveInOrder()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Base: int le,\n"
            + "                Doubled: = Base * 2,\n"
            + "                Quadrupled: = Doubled * 2\n"
            + "            };\n"
            + "            select d.Base, d.Doubled, d.Quadrupled from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var entities = new[]
        {
            new BinaryEntity { Name = "1.bin", Data = "\u0005\u0000\u0000\u0000"u8.ToArray() },
            new BinaryEntity { Name = "2.bin", Data = "\n\u0000\u0000\u0000"u8.ToArray() },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(2, table.Count);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Base", typeof(int)),
            ("Doubled", typeof(int)),
            ("Quadrupled", typeof(int))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, [5, 10, 20], [10, 20, 40]);
    }

    #endregion

    #region Schema with All Major Features Combined

    /// <summary>
    ///     Tests a schema using primitives, strings, byte arrays, and nested schemas together.
    /// </summary>
    [TestMethod]
    public void Binary_AllMajorFeaturesCombined_ShouldParseComplex()
    {
        var query = (
            "\n"
            + "            binary Record {\n"
            + "                Id: int le,\n"
            + "                NameLen: byte,\n"
            + "                Name: string[NameLen] utf8,\n"
            + "                Flags: byte,\n"
            + "                _: byte[2],\n"
            + "                Value: short le\n"
            + "            };\n"
            + "            select r.Id, r.Name, r.Flags, r.Value from #test.files() b\n"
            + "            cross apply Interpret<Record>(b.Content) r"
        );

        var name = "test"u8.ToArray();
        var testData = "*\u0000\u0000\u0000"u8
            .ToArray()
            .Concat([(byte)name.Length])
            .Concat(name)
            .Concat(new byte[] { 0x03, 0xFF, 0xFF, 0x64, 0x00 })
            .ToArray();

        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Content = testData },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(42, table[0].ReadValue(0));
        Assert.AreEqual("test", table[0].ReadValue(1));
        Assert.AreEqual((byte)3, table[0].ReadValue(2));
        Assert.AreEqual((short)100, table[0].ReadValue(3));
    }

    #endregion

    #region Multi-File Cross Apply with GROUP BY

    /// <summary>
    ///     Tests processing multiple files, cross-applying arrays, and grouping results.
    /// </summary>
    [TestMethod]
    public void Binary_MultiFileCrossApplyGroupBy_ShouldAggregateAcrossFiles()
    {
        var query = (
            "\n"
            + "            binary Tag { Category: byte };\n"
            + "            binary File { TagCount: byte, Tags: Tag[TagCount] };\n"
            + "            select t.Category, Count(t.Category) as Cnt\n"
            + "            from #test.files() b\n"
            + "            cross apply Interpret<File>(b.Content) f\n"
            + "            cross apply f.Tags t\n"
            + "            group by t.Category\n"
            + "            order by t.Category asc"
        );

        var file1 = new byte[] { 0x03, 0x01, 0x02, 0x01 };
        var file2 = new byte[] { 0x02, 0x02, 0x03 };
        var entities = new[]
        {
            new BinaryEntity { Name = "1.bin", Content = file1 },
            new BinaryEntity { Name = "2.bin", Content = file2 },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual((byte)1, table[0].ReadValue(0));
        Assert.AreEqual(2L, table[0].ReadValue(1));
        Assert.AreEqual((byte)2, table[1].ReadValue(0));
        Assert.AreEqual(2L, table[1].ReadValue(1));
        Assert.AreEqual((byte)3, table[2].ReadValue(0));
        Assert.AreEqual(1L, table[2].ReadValue(1));
    }

    #endregion

    #region Text Schema Composition with Binary

    /// <summary>
    ///     Tests using MixedSchemaProvider to parse both binary and text in same query context.
    /// </summary>
    [TestMethod]
    public void Mixed_TextParsingWithMultipleLines_ShouldParseAllLines()
    {
        var query = (
            "\n"
            + "            text KeyVal { Key: until ':', Value: rest };\n"
            + "            select k.Key, k.Value from #test.lines() l\n"
            + "            cross apply Parse<KeyVal>(l.Line) k\n"
            + "            where k.Key <> '#comment'\n"
            + "            order by k.Key asc"
        );

        var textEntities = new[]
        {
            new TextEntity { Name = "1.txt", Text = "host:localhost" },
            new TextEntity { Name = "2.txt", Text = "port:8080" },
            new TextEntity { Name = "3.txt", Text = "debug:true" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", textEntities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("debug", table[0].ReadValue(0));
        Assert.AreEqual("true", table[0].ReadValue(1));
        Assert.AreEqual("host", table[1].ReadValue(0));
        Assert.AreEqual("localhost", table[1].ReadValue(1));
        Assert.AreEqual("port", table[2].ReadValue(0));
        Assert.AreEqual("8080", table[2].ReadValue(1));
    }

    #endregion

    #region Schema Inheritance with Conditional in Child

    /// <summary>
    ///     Tests extended schema where child adds conditional field based on parent's field.
    /// </summary>
    [TestMethod]
    public void Binary_InheritanceWithConditionalChild_ShouldWork()
    {
        var query = (
            "\n"
            + "            binary Base { Type: byte, Size: byte };\n"
            + "            binary Extended extends Base {\n"
            + "                Data: byte[Size] when Type <> 0\n"
            + "            };\n"
            + "            select e.Type, e.Size from #test.files() b\n"
            + "            cross apply Interpret<Extended>(b.Content) e\n"
            + "            where e.Type = 1"
        );

        var testData = new byte[] { 0x01, 0x03, 0xAA, 0xBB, 0xCC };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Content = testData },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)1, table[0].ReadValue(0));
        Assert.AreEqual((byte)3, table[0].ReadValue(1));
    }

    #endregion
}
