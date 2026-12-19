using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

public partial class StressTestsRound2InterpretationSchemasTests
{
    #region Category 3: String & Encoding Edge Cases

    /// <summary>
    ///     Zero-length string: string[0] should produce empty string.
    /// </summary>
    [TestMethod]
    public void R2_Binary_ZeroLengthString_ShouldReturnEmpty()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Tag: byte,\n"
            + "                Name: string[0] utf8\n"
            + "            };\n"
            + "            select r.Tag, r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        var data = new byte[] { 0x42 };
        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual((byte)0x42, table[0].ReadValue(0));
        Assert.AreEqual(string.Empty, table[0].ReadValue(1));
    }

    /// <summary>
    ///     String of all whitespace with trim modifier should produce empty string.
    /// </summary>
    [TestMethod]
    public void R2_Binary_AllWhitespaceStringTrimmed_ShouldBeEmpty()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Name: string[8] utf8 trim\n"
            + "            };\n"
            + "            select r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        var data = "        "u8.ToArray(); // 8 spaces
        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual(string.Empty, table[0].ReadValue(0));
    }

    /// <summary>
    ///     Nullterm on string that is all nulls should produce empty string.
    /// </summary>
    [TestMethod]
    public void R2_Binary_AllNullsNullterm_ShouldReturnEmpty()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Name: string[8] utf8 nullterm\n"
            + "            };\n"
            + "            select r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        var data = new byte[8]; // all zeros
        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual(string.Empty, table[0].ReadValue(0));
    }

    /// <summary>
    ///     String field sized by expression: string[Len * 2].
    /// </summary>
    [TestMethod]
    public void R2_Binary_StringSizeByExpression_ShouldParseCorrectly()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Len: byte,\n"
            + "                Name: string[Len * 2] utf8\n"
            + "            };\n"
            + "            select r.Len, r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        using var ms = new MemoryStream();
        ms.WriteByte(3); // Len=3 → string size = 6
        ms.Write("Hello!"u8.ToArray()); // 6 bytes
        var data = ms.ToArray();

        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual((byte)3, table[0].ReadValue(0));
        Assert.AreEqual("Hello!", table[0].ReadValue(1));
    }

    /// <summary>
    ///     rtrim should only trim trailing, not leading whitespace.
    /// </summary>
    [TestMethod]
    public void R2_Binary_RtrimPreservesLeadingWhitespace()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Name: string[10] utf8 rtrim\n"
            + "            };\n"
            + "            select r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        var data = "  Hello   "u8.ToArray(); // 10 bytes: 2 leading + "Hello" + 3 trailing
        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual("  Hello", table[0].ReadValue(0));
    }

    /// <summary>
    ///     ltrim should only trim leading, not trailing whitespace.
    /// </summary>
    [TestMethod]
    public void R2_Binary_LtrimPreservesTrailingWhitespace()
    {
        var query = (
            "\n"
            + "            binary Rec {\n"
            + "                Name: string[10] utf8 ltrim\n"
            + "            };\n"
            + "            select r.Name\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Rec>(f.Content) r"
        );

        var data = "  Hello   "u8.ToArray(); // 10 bytes
        var entities = new[]
        {
            new BinaryEntity { Name = "a.bin", Content = data },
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
        Assert.AreEqual("Hello   ", table[0].ReadValue(0));
    }

    #endregion
}
