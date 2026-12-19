using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class BinaryOrTextualSchemaFeaturesTests
{
    #region Session 8: Code Generation Coverage Tests

    /// <summary>
    ///     Tests that conditional value type fields become nullable.
    /// </summary>
    [TestMethod]
    public void Query_SelectInterpret_ConditionalValueType_ShouldBeNullable()
    {
        var query = (
            "\n"
            + "            binary Message {\n"
            + "                HasValue: byte,\n"
            + "                Value: int le when HasValue <> 0\n"
            + "            };\n"
            + "            select\n"
            + "                m.HasValue,\n"
            + "                m.Value\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Message>(f.Content) m"
        );

        var data = new byte[] { 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "msg.bin", Content = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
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
        Assert.AreEqual((byte)0, table[0].ReadValue(0));
        Assert.IsNull(table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests nested schema property access in SELECT.
    /// </summary>
    [TestMethod]
    public void Query_SelectInterpret_NestedSchema_ShouldAccessNestedProperties()
    {
        var query = (
            "\n"
            + "            binary Inner {\n"
            + "                X: short le,\n"
            + "                Y: short le\n"
            + "            };\n"
            + "            binary Outer {\n"
            + "                Id: byte,\n"
            + "                Point: Inner\n"
            + "            };\n"
            + "            select\n"
            + "                o.Id,\n"
            + "                o.Point.X,\n"
            + "                o.Point.Y\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<Outer>(f.Content) o"
        );

        var data = new byte[] { 0x42, 0x0A, 0x00, 0x14, 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "data.bin", Content = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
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
        Assert.AreEqual((byte)0x42, table[0].ReadValue(0));
        Assert.AreEqual((short)10, table[0].ReadValue(1));
        Assert.AreEqual((short)20, table[0].ReadValue(2));
    }

    #endregion

    #region Session 9: Real-World Format Tests

    /// <summary>
    ///     Tests parsing a simple TLV (Type-Length-Value) structure.
    /// </summary>
    [TestMethod]
    public void Query_RealWorld_TlvStructure_ShouldParse()
    {
        var query = (
            "\n"
            + "            binary TlvRecord {\n"
            + "                Type: byte,\n"
            + "                Length: byte,\n"
            + "                Value: byte[Length]\n"
            + "            };\n"
            + "            select\n"
            + "                t.Type,\n"
            + "                t.Length,\n"
            + "                t.Value\n"
            + "            from #test.files() f\n"
            + "            cross apply Interpret<TlvRecord>(f.Content) t"
        );

        var data = new byte[] { 0x01, 0x03, 0xAA, 0xBB, 0xCC };
        var entities = new[]
        {
            new BinaryEntity { Name = "tlv.bin", Content = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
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
        Assert.AreEqual((byte)0x01, table[0].ReadValue(0));
        Assert.AreEqual((byte)0x03, table[0].ReadValue(1));
        var value = (byte[])table[0].ReadValue(2);
        Assert.HasCount(3, value);
        Assert.AreEqual((byte)0xAA, value[0]);
    }

    /// <summary>
    ///     Tests parsing a log line with timestamp and message.
    /// </summary>
    [TestMethod]
    public void Query_RealWorld_SimpleLogLine_ShouldParse()
    {
        var query = (
            "\n"
            + "            text LogLine {\n"
            + "                Timestamp: until ' ',\n"
            + "                Level: until ' ',\n"
            + "                Message: rest\n"
            + "            };\n"
            + "            select\n"
            + "                l.Timestamp,\n"
            + "                l.Level,\n"
            + "                l.Message\n"
            + "            from #test.lines() f\n"
            + "            cross apply Parse<LogLine>(f.Line) l"
        );

        var entities = new[]
        {
            new TextEntity { Name = "log.txt", Text = "2024-01-15T10:30:00 INFO Application started successfully" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("2024-01-15T10:30:00", table[0].ReadValue(0));
        Assert.AreEqual("INFO", table[0].ReadValue(1));
        Assert.AreEqual("Application started successfully", table[0].ReadValue(2));
    }

    /// <summary>
    ///     Tests parsing environment variable format.
    /// </summary>
    [TestMethod]
    public void Query_RealWorld_EnvVariable_ShouldParse()
    {
        var query = (
            "\n"
            + "            text EnvVar {\n"
            + "                Name: until '=',\n"
            + "                Value: rest\n"
            + "            };\n"
            + "            select\n"
            + "                e.Name,\n"
            + "                e.Value\n"
            + "            from #test.lines() f\n"
            + "            cross apply Parse<EnvVar>(f.Line) e"
        );

        var entities = new[]
        {
            new TextEntity { Name = "env1", Text = "PATH=/usr/bin:/usr/local/bin" },
            new TextEntity { Name = "env2", Text = "HOME=/home/user" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        var names = new HashSet<string> { (string)table[0].ReadValue(0), (string)table[1].ReadValue(0) };
        var values = new HashSet<string> { (string)table[0].ReadValue(1), (string)table[1].ReadValue(1) };
        Assert.Contains("PATH", names);
        Assert.Contains("HOME", names);
        Assert.Contains("/usr/bin:/usr/local/bin", values);
        Assert.Contains("/home/user", values);
    }

    #endregion
}
