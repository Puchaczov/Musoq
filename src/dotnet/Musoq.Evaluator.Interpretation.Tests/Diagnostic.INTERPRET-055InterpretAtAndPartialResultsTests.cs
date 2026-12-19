using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Schema.Interpreters;

namespace Musoq.Evaluator.Tests;

public partial class BinaryOrTextualSchemaFeaturesTests
{
    [TestMethod]
    public void Query_InterpretAt_ValidOffset_ShouldPreserveFieldTypesAndValues()
    {
        var query = (
            "\n"
            + "            binary PositionedPacket {\n"
            + "                Magic: int le,\n"
            + "                Version: byte\n"
            + "            };\n"
            + "            select p.Magic, p.Version\n"
            + "            from #test.files() f\n"
            + "            cross apply InterpretAt<PositionedPacket>(f.Content, 3) p"
        );

        var data = new byte[] { 0xAA, 0xBB, 0xCC, 0x78, 0x56, 0x34, 0x12, 0x09 };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>>
            {
                { "#test", [new BinaryEntity { Name = "positioned.bin", Content = data }] },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        TableMaterializationTestHelper.AssertColumns(table, ("Magic", typeof(int)), ("Version", typeof(byte)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [0x12345678, (byte)9]);
    }

    [TestMethod]
    public void Query_InterpretAt_InvalidOffsets_ShouldExposeStructuredPositionErrors()
    {
        var data = new byte[] { 0x01, 0x02, 0x03, 0x04 };

        var negative = ExecuteInterpretAtWithOffset(-1, data);
        Assert.AreEqual(ParseErrorCode.InvalidPosition, negative.ErrorCode);
        Assert.AreEqual("PositionedPacket", negative.SchemaName);
        Assert.IsNull(negative.FieldName);
        Assert.AreEqual(-1, negative.Position);
        StringAssert.Contains(negative.Details, "negative");

        var pastEnd = ExecuteInterpretAtWithOffset(data.Length + 1, data);
        Assert.AreEqual(ParseErrorCode.InvalidPosition, pastEnd.ErrorCode);
        Assert.AreEqual("PositionedPacket", pastEnd.SchemaName);
        Assert.IsNull(pastEnd.FieldName);
        Assert.AreEqual(data.Length + 1, pastEnd.Position);
        StringAssert.Contains(pastEnd.Details, "past the end");
    }

    [TestMethod]
    public void Query_PartialInterpret_Failure_ShouldRetainFieldsBeforeFailure()
    {
        var query = (
            "\n"
            + "            binary DebugPacket {\n"
            + "                Magic: int le,\n"
            + "                Version: byte\n"
            + "            };\n"
            + "            select\n"
            + "                f.Name,\n"
            + "                p.ParsedFields,\n"
            + "                p.ErrorField,\n"
            + "                p.ErrorMessage,\n"
            + "                p.BytesConsumed\n"
            + "            from #test.files() f\n"
            + "            cross apply PartialInterpret<DebugPacket>(f.Content) p\n"
            + "            order by f.Name"
        );

        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>>
            {
                {
                    "#test",
                    [
                        new BinaryEntity { Name = "01-valid.bin", Content = [0x78, 0x56, 0x34, 0x12, 0x07] },
                        new BinaryEntity { Name = "02-truncated.bin", Content = [0x78, 0x56, 0x34, 0x12] },
                    ]
                },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(2, table.Count);
        var successfulFields = PartialPayloadAssertions.CompletedValues(table[0].ReadValue(1)!);
        Assert.AreEqual(0x12345678, successfulFields["Magic"]);
        Assert.AreEqual((byte)7, successfulFields["Version"]);
        Assert.IsNull(table[0].ReadValue(2));
        Assert.IsNull(table[0].ReadValue(3));
        Assert.AreEqual(5, table[0].ReadValue(4));

        var failedFields = PartialPayloadAssertions.CompletedValues(table[1].ReadValue(1)!);
        Assert.AreEqual(0x12345678, failedFields["Magic"]);
        Assert.IsFalse(failedFields.ContainsKey("Version"));
        Assert.AreEqual("Version", table[1].ReadValue(2));
        StringAssert.Contains((string)table[1].ReadValue(3)!, "ISE0001");
        Assert.AreEqual(4, table[1].ReadValue(4));
    }

    [TestMethod]
    public void Query_PartialParse_Failure_ShouldRetainFieldsBeforeFailure()
    {
        var query = (
            "\n"
            + "            text KeyValue {\n"
            + "                Key: until '=',\n"
            + "                Value: chars[5]\n"
            + "            };\n"
            + "            select\n"
            + "                f.Name,\n"
            + "                p.ParsedFields,\n"
            + "                p.ErrorField,\n"
            + "                p.ErrorMessage,\n"
            + "                p.BytesConsumed\n"
            + "            from #test.lines() f\n"
            + "            cross apply PartialParse<KeyValue>(f.Text) p\n"
            + "            order by f.Name"
        );

        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>>
            {
                {
                    "#test",
                    [
                        new TextEntity { Name = "01-valid.txt", Text = "host=abcde" },
                        new TextEntity { Name = "02-truncated.txt", Text = "host=" },
                    ]
                },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(2, table.Count);
        var successfulFields = PartialPayloadAssertions.CompletedValues(table[0].ReadValue(1)!);
        Assert.AreEqual("host", successfulFields["Key"]);
        Assert.AreEqual("abcde", successfulFields["Value"]);
        Assert.IsNull(table[0].ReadValue(2));
        Assert.IsNull(table[0].ReadValue(3));
        Assert.AreEqual("host=abcde".Length, table[0].ReadValue(4));

        var failedFields = PartialPayloadAssertions.CompletedValues(table[1].ReadValue(1)!);
        Assert.AreEqual("host", failedFields["Key"]);
        Assert.IsFalse(failedFields.ContainsKey("Value"));
        Assert.AreEqual("Value", table[1].ReadValue(2));
        StringAssert.Contains((string)table[1].ReadValue(3)!, "ISE0001");
        Assert.AreEqual("host=".Length, table[1].ReadValue(4));
    }

    [TestMethod]
    public void Query_PartialInterpret_NestedFailure_ShouldReportQualifiedFieldPath()
    {
        var query = (
            "\n"
            + "            binary InnerPacket {\n"
            + "                Value: int le\n"
            + "            };\n"
            + "            binary OuterPacket {\n"
            + "                Header: byte,\n"
            + "                Payload: InnerPacket,\n"
            + "                Tail: byte\n"
            + "            };\n"
            + "            select p.ParsedFields, p.ErrorField, p.ErrorMessage, p.BytesConsumed\n"
            + "            from #test.files() f\n"
            + "            cross apply PartialInterpret<OuterPacket>(f.Content) p"
        );

        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>>
            {
                { "#test", [new BinaryEntity { Name = "nested.bin", Content = [0x07, 0x2A] }] },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        var parsedFields = PartialPayloadAssertions.CompletedValues(table[0].ReadValue(0)!);
        Assert.AreEqual((byte)7, parsedFields["Header"]);
        Assert.IsFalse(parsedFields.ContainsKey("Payload"));
        Assert.AreEqual("Payload.Value", table[0].ReadValue(1));
        StringAssert.Contains((string)table[0].ReadValue(2)!, "ISE0001");
        StringAssert.Contains((string)table[0].ReadValue(2)!, "Payload.Value");
        Assert.AreEqual(1, table[0].ReadValue(3));
    }

    [TestMethod]
    public void Query_PartialParse_NestedFailure_ShouldReportQualifiedFieldPath()
    {
        var query = (
            "\n"
            + "            text InnerText {\n"
            + "                Key: until ':',\n"
            + "                Value: chars[3]\n"
            + "            };\n"
            + "            text OuterText {\n"
            + "                Prefix: until '|',\n"
            + "                Payload: InnerText,\n"
            + "                Tail: rest\n"
            + "            };\n"
            + "            select p.ParsedFields, p.ErrorField, p.ErrorMessage, p.BytesConsumed\n"
            + "            from #test.lines() f\n"
            + "            cross apply PartialParse<OuterText>(f.Text) p"
        );

        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>>
            {
                { "#test", [new TextEntity { Name = "nested.txt", Text = "root|k:ab" }] },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        var parsedFields = PartialPayloadAssertions.CompletedValues(table[0].ReadValue(0)!);
        Assert.AreEqual("root", parsedFields["Prefix"]);
        Assert.IsFalse(parsedFields.ContainsKey("Payload"));
        Assert.AreEqual("Payload.Value", table[0].ReadValue(1));
        StringAssert.Contains((string)table[0].ReadValue(2)!, "ISE0001");
        StringAssert.Contains((string)table[0].ReadValue(2)!, "Payload.Value");
        Assert.AreEqual(7, table[0].ReadValue(3));
    }

    private ParseException ExecuteInterpretAtWithOffset(int offset, byte[] data)
    {
        var query =
            $"\n            binary PositionedPacket {{\n                Value: int le\n            }};\n            select p.Value\n            from #test.files() f\n            cross apply InterpretAt<PositionedPacket>(f.Content, {offset}) p";
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>>
            {
                { "#test", [new BinaryEntity { Name = "invalid-offset.bin", Content = data }] },
            }
        );

        var vm = CompileGeneratedQuery(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        return Assert.ThrowsExactly<ParseException>(() =>
        {
            var table = vm.RunTable(CancellationToken.None);
            _ = table.Count;
        });
    }
}
