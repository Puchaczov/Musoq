using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class DiagnosticBinary040BinaryInterpretationTests : BinaryOrTextualEvaluatorTestBase
{
    [TestMethod]
    public void BinaryInterpretation_AllPrimitiveTypes_WithBothByteOrders_ShouldDecode()
    {
        const string query = (
            "\n"
            + "            binary PrimitiveRecord {\n"
            + "                ByteValue: byte,\n"
            + "                SByteValue: sbyte,\n"
            + "                ShortValue: short be,\n"
            + "                UShortValue: ushort le,\n"
            + "                IntValue: int be,\n"
            + "                UIntValue: uint le,\n"
            + "                LongValue: long be,\n"
            + "                ULongValue: ulong le,\n"
            + "                FloatValue: float be,\n"
            + "                DoubleValue: double le\n"
            + "            };\n"
            + "            select\n"
            + "                r.ByteValue,\n"
            + "                r.SByteValue,\n"
            + "                r.ShortValue,\n"
            + "                r.UShortValue,\n"
            + "                r.IntValue,\n"
            + "                r.UIntValue,\n"
            + "                r.LongValue,\n"
            + "                r.ULongValue,\n"
            + "                r.FloatValue,\n"
            + "                r.DoubleValue\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<PrimitiveRecord>(f.Content) r"
        );

        var data = new byte[42];
        var offset = 0;
        data[offset++] = 0xA5;
        data[offset++] = unchecked((byte)(sbyte)-2);
        BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(offset, 2), -4660);
        offset += 2;
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), 60000);
        offset += 2;
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(offset, 4), 0x12345678);
        offset += 4;
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset, 4), 0x89ABCDEFu);
        offset += 4;
        BinaryPrimitives.WriteInt64BigEndian(data.AsSpan(offset, 8), -0x0102030405060708L);
        offset += 8;
        BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(offset, 8), 0xFEDCBA9876543210UL);
        offset += 8;
        BinaryPrimitives.WriteSingleBigEndian(data.AsSpan(offset, 4), 3.25f);
        offset += 4;
        BinaryPrimitives.WriteDoubleLittleEndian(data.AsSpan(offset, 8), -12.5d);

        var table = CompileGeneratedQuery(
                query,
                Guid.NewGuid().ToString(),
                new BinarySchemaProvider(
                    new Dictionary<string, IEnumerable<BinaryEntity>>
                    {
                        ["#test"] = [new BinaryEntity { Name = "primitive.bin", Content = data }],
                    }
                ),
                LoggerResolver,
                TestCompilationOptions
            )
            .RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)0xA5, table[0].ReadValue(0));
        Assert.AreEqual((sbyte)-2, table[0].ReadValue(1));
        Assert.AreEqual((short)-4660, table[0].ReadValue(2));
        Assert.AreEqual((ushort)60000, table[0].ReadValue(3));
        Assert.AreEqual(0x12345678, table[0].ReadValue(4));
        Assert.AreEqual(0x89ABCDEFu, table[0].ReadValue(5));
        Assert.AreEqual(-0x0102030405060708L, table[0].ReadValue(6));
        Assert.AreEqual(0xFEDCBA9876543210UL, table[0].ReadValue(7));
        Assert.AreEqual(3.25f, (float)table[0].ReadValue(8), 0.00001f);
        Assert.AreEqual(-12.5d, (double)table[0].ReadValue(9), 0.0000001d);
    }

    [TestMethod]
    public void BinaryInterpretation_ByteArraysAndEncodedStrings_ShouldHonorWidthsAndModifiers()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        const string query = (
            "\n"
            + "            binary Framed {\n"
            + "                Length: byte,\n"
            + "                Payload: byte[Length],\n"
            + "                Utf8Value: string[5] utf8,\n"
            + "                Utf16LeValue: string[4] utf16le,\n"
            + "                Utf16BeValue: string[4] utf16be,\n"
            + "                AsciiValue: string[3] ascii,\n"
            + "                Latin1Value: string[4] latin1,\n"
            + "                EbcdicValue: string[4] ebcdic,\n"
            + "                TrimmedValue: string[8] ascii trim,\n"
            + "                LeftTrimmedValue: string[7] ascii ltrim,\n"
            + "                RightTrimmedValue: string[7] ascii rtrim,\n"
            + "                NullTerminatedValue: string[8] ascii nullterm,\n"
            + "                Tail: byte\n"
            + "            };\n"
            + "            select\n"
            + "                r.Length,\n"
            + "                r.Payload,\n"
            + "                r.Utf8Value,\n"
            + "                r.Utf16LeValue,\n"
            + "                r.Utf16BeValue,\n"
            + "                r.AsciiValue,\n"
            + "                r.Latin1Value,\n"
            + "                r.EbcdicValue,\n"
            + "                r.TrimmedValue,\n"
            + "                r.LeftTrimmedValue,\n"
            + "                r.RightTrimmedValue,\n"
            + "                r.NullTerminatedValue,\n"
            + "                r.Tail\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Framed>(f.Content) r"
        );

        var data = new List<byte> { 3, 0xAA, 0xBB, 0xCC };
        data.AddRange("Hello"u8.ToArray());
        data.AddRange(Encoding.Unicode.GetBytes("Hi"));
        data.AddRange(Encoding.BigEndianUnicode.GetBytes("Yo"));
        data.AddRange("ABC"u8.ToArray());
        data.AddRange(Encoding.Latin1.GetBytes("Café"));
        data.AddRange(Encoding.GetEncoding(37).GetBytes("CICS"));
        data.AddRange("  Hi    "u8.ToArray());
        data.AddRange("  Left "u8.ToArray());
        data.AddRange("Right  "u8.ToArray());
        data.AddRange([0x47, 0x6F, 0x00, 0x3F, 0x3F, 0x3F, 0x3F, 0x3F]);
        data.Add(0x5A);

        var table = CompileGeneratedQuery(
                query,
                Guid.NewGuid().ToString(),
                new BinarySchemaProvider(
                    new Dictionary<string, IEnumerable<BinaryEntity>>
                    {
                        ["#test"] = [new BinaryEntity { Name = "strings.bin", Content = data.ToArray() }],
                    }
                ),
                LoggerResolver,
                TestCompilationOptions
            )
            .RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)3, table[0].ReadValue(0));
        CollectionAssert.AreEqual(new byte[] { 0xAA, 0xBB, 0xCC }, (byte[])table[0].ReadValue(1));
        Assert.AreEqual("Hello", table[0].ReadValue(2));
        Assert.AreEqual("Hi", table[0].ReadValue(3));
        Assert.AreEqual("Yo", table[0].ReadValue(4));
        Assert.AreEqual("ABC", table[0].ReadValue(5));
        Assert.AreEqual("Café", table[0].ReadValue(6));
        Assert.AreEqual("CICS", table[0].ReadValue(7));
        Assert.AreEqual("Hi", table[0].ReadValue(8));
        Assert.AreEqual("Left ", table[0].ReadValue(9));
        Assert.AreEqual("Right", table[0].ReadValue(10));
        Assert.AreEqual("Go", table[0].ReadValue(11));
        Assert.AreEqual((byte)0x5A, table[0].ReadValue(12));
    }

    [TestMethod]
    public void BinaryInterpretation_ZeroLengthByteArray_ShouldPreserveFollowingFieldBoundary()
    {
        const string query = (
            "\n"
            + "            binary EmptyPayload {\n"
            + "                Payload: byte[0],\n"
            + "                Tail: byte\n"
            + "            };\n"
            + "            select r.Payload, r.Tail\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<EmptyPayload>(f.Content) r"
        );

        var table = CompileGeneratedQuery(
                query,
                Guid.NewGuid().ToString(),
                new BinarySchemaProvider(
                    new Dictionary<string, IEnumerable<BinaryEntity>>
                    {
                        ["#test"] = [new BinaryEntity { Name = "empty.bin", Content = [0x5A] }],
                    }
                ),
                LoggerResolver,
                TestCompilationOptions
            )
            .RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.IsEmpty((byte[])table[0].ReadValue(0));
        Assert.AreEqual((byte)0x5A, table[0].ReadValue(1));
    }
}
