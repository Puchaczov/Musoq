using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     BUG PROBE: Computed fields with bitwise operations in binary schemas.
///     Per spec section 4.6: Computed fields can use &amp;, |, ^, &gt;&gt;, &lt;&lt; operators.
///     No E2E coverage for bitwise computed fields in interpretation schemas.
/// </summary>
[TestClass]
public class BugProbeComputedBitwiseTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    /// <summary>
    ///     PROBE: Computed field with bitwise AND (&amp;) operator.
    ///     Spec 4.6 example: "IsCompressed: = (RawFlags &amp; 0x01) &lt;&gt; 0"
    ///     Expected: Bitwise AND should extract flag bit.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedBitwiseAnd_ShouldExtractFlagBit()
    {
        var query = (
            "\n"
            + "            binary Data {\n"
            + "                Flags: byte,\n"
            + "                HasBit0: = (Flags & 1) <> 0,\n"
            + "                HasBit1: = (Flags & 2) <> 0,\n"
            + "                HasBit7: = (Flags & 128) <> 0\n"
            + "            };\n"
            + "            select d.Flags, d.HasBit0, d.HasBit1, d.HasBit7 from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d\n"
            + "            order by d.Flags asc"
        );

        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Data = [0x83] }, // bits 0,1,7
            new BinaryEntity { Name = "b.bin", Data = [0x02] }, // bit 1 only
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
        // 0x02 = bit 1 only
        Assert.AreEqual((byte)0x02, table[0].ReadValue(0));
        Assert.IsFalse((bool?)table[0].ReadValue(1)); // HasBit0 = false
        Assert.IsTrue((bool?)table[0].ReadValue(2)); // HasBit1 = true
        Assert.IsFalse((bool?)table[0].ReadValue(3)); // HasBit7 = false
        // 0x83 = bits 0,1,7
        Assert.AreEqual((byte)0x83, table[1].ReadValue(0));
        Assert.IsTrue((bool?)table[1].ReadValue(1)); // HasBit0 = true
        Assert.IsTrue((bool?)table[1].ReadValue(2)); // HasBit1 = true
        Assert.IsTrue((bool?)table[1].ReadValue(3)); // HasBit7 = true
    }

    /// <summary>
    ///     PROBE: Computed field with bitwise right shift (&gt;&gt;).
    ///     Spec 4.6 example: "Priority: = (RawFlags &gt;&gt; 4) &amp; 0x0F"
    ///     Expected: Shift and mask should extract nibble.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedBitwiseShift_ShouldExtractNibble()
    {
        var query = (
            "\n"
            + "            binary Data {\n"
            + "                Flags: byte,\n"
            + "                HighNibble: = (Flags >> 4) & 0x0F,\n"
            + "                LowNibble: = Flags & 0x0F\n"
            + "            };\n"
            + "            select d.Flags, d.HighNibble, d.LowNibble from #test.files() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var testData = new byte[] { 0xA3 }; // high=0xA (10), low=0x3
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
        Assert.AreEqual((byte)0xA3, table[0].ReadValue(0));
        Assert.AreEqual(10, table[0].ReadValue(1)); // high nibble
        Assert.AreEqual(3, table[0].ReadValue(2)); // low nibble
    }

    /// <summary>
    ///     PROBE: Computed field with bitwise OR (|).
    ///     Spec 6.3 operators: bitwise | is a valid operator.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedBitwiseOr_ShouldCombineBits()
    {
        var query = (
            "\n"
            + "            binary Data {\n"
            + "                Low: byte,\n"
            + "                High: byte,\n"
            + "                Combined: = (High << 8) | Low\n"
            + "            };\n"
            + "            select d.Low, d.High, d.Combined from #test.files() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var testData = new byte[] { 0x34, 0x12 }; // Low=0x34, High=0x12 -> Combined=0x1234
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
        Assert.AreEqual((byte)0x34, table[0].ReadValue(0));
        Assert.AreEqual((byte)0x12, table[0].ReadValue(1));
        Assert.AreEqual(0x1234, table[0].ReadValue(2));
    }
}
