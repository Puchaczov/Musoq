using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     Feature tests for Text Schema 'until' Delimiter Capture (Section 5.4.1 of specification).
///     Tests capturing content up to a delimiter.
/// </summary>
[TestClass]
public class TextUntilFeatureTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    #region Section 5.4.1: Until with Empty Captures

    /// <summary>
    ///     Tests until when delimiter is at start (empty capture).
    /// </summary>
    [TestMethod]
    public void Text_Until_DelimiterAtStart_ShouldReturnEmpty()
    {
        var query = (
            "\n"
            + "            text Data { \n"
            + "                Key: until '=',\n"
            + "                Value: rest \n"
            + "            };\n"
            + "            select d.Key, d.Value from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "=value" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("", table[0].ReadValue(0));
        Assert.AreEqual("value", table[0].ReadValue(1));
    }

    #endregion

    #region Section 5.4.1: Until in WHERE Clause

    /// <summary>
    ///     Tests filtering by until-captured field.
    /// </summary>
    [TestMethod]
    public void Text_Until_InWhereClause_ShouldFilter()
    {
        var query = (
            "\n"
            + "            text KeyValue { \n"
            + "                Key: until '=',\n"
            + "                Value: rest \n"
            + "            };\n"
            + "            select k.Value from #test.lines() l\n"
            + "            cross apply Parse<KeyValue>(l.Line) k\n"
            + "            where k.Key = 'host'"
        );

        var entities = new[]
        {
            new TextEntity { Name = "line1", Text = "host=localhost" },
            new TextEntity { Name = "line2", Text = "port=8080" },
            new TextEntity { Name = "line3", Text = "host=example.com" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        TableMaterializationTestHelper.AssertColumns(table, ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["localhost"], ["example.com"]);
    }

    #endregion

    #region Section 5.4.1: Until with Multiple Lines

    /// <summary>
    ///     Tests parsing multiple lines with until.
    /// </summary>
    [TestMethod]
    public void Text_Until_MultipleRows_ShouldParseAll()
    {
        var query = (
            "\n"
            + "            text KeyValue { \n"
            + "                Key: until ':',\n"
            + "                Value: rest trim\n"
            + "            };\n"
            + "            select k.Key, k.Value from #test.lines() l\n"
            + "            cross apply Parse<KeyValue>(l.Line) k\n"
            + "            order by k.Key"
        );

        var entities = new[]
        {
            new TextEntity { Name = "line1", Text = "alpha: one" },
            new TextEntity { Name = "line2", Text = "beta: two" },
            new TextEntity { Name = "line3", Text = "gamma: three" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("alpha", table[0].ReadValue(0));
        Assert.AreEqual("one", table[0].ReadValue(1));
        Assert.AreEqual("beta", table[1].ReadValue(0));
        Assert.AreEqual("gamma", table[2].ReadValue(0));
    }

    #endregion

    #region Section 5.4.1: Basic Until

    /// <summary>
    ///     Tests basic until delimiter capture.
    /// </summary>
    [TestMethod]
    public void Text_Until_BasicDelimiter_ShouldCapture()
    {
        var query = (
            "\n"
            + "            text KeyValue { \n"
            + "                Key: until ':',\n"
            + "                Value: rest \n"
            + "            };\n"
            + "            select k.Key, k.Value from #test.lines() l\n"
            + "            cross apply Parse<KeyValue>(l.Line) k"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "name:John" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("name", table[0].ReadValue(0));
        Assert.AreEqual("John", table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests until with space delimiter.
    /// </summary>
    [TestMethod]
    public void Text_Until_SpaceDelimiter_ShouldCapture()
    {
        var query = (
            "\n"
            + "            text Words { \n"
            + "                First: until ' ',\n"
            + "                Second: until ' ',\n"
            + "                Third: rest \n"
            + "            };\n"
            + "            select w.First, w.Second, w.Third from #test.lines() l\n"
            + "            cross apply Parse<Words>(l.Line) w"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "one two three" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("one", table[0].ReadValue(0));
        Assert.AreEqual("two", table[0].ReadValue(1));
        Assert.AreEqual("three", table[0].ReadValue(2));
    }

    /// <summary>
    ///     Tests until with multi-character delimiter.
    /// </summary>
    [TestMethod]
    public void Text_Until_MultiCharDelimiter_ShouldCapture()
    {
        var query = (
            "\n"
            + "            text Data { \n"
            + "                Before: until '::',\n"
            + "                After: rest \n"
            + "            };\n"
            + "            select d.Before, d.After from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "header::body" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("header", table[0].ReadValue(0));
        Assert.AreEqual("body", table[0].ReadValue(1));
    }

    #endregion

    #region Section 5.4.1: Multiple Until Fields

    /// <summary>
    ///     Tests multiple until fields in sequence.
    /// </summary>
    [TestMethod]
    public void Text_Until_MultipleFields_ShouldParseSequentially()
    {
        var query = (
            "\n"
            + "            text LogEntry { \n"
            + "                Date: until ' ',\n"
            + "                Time: until ' ',\n"
            + "                Level: until ':',\n"
            + "                Message: rest \n"
            + "            };\n"
            + "            select e.Date, e.Time, e.Level, e.Message from #test.lines() l\n"
            + "            cross apply Parse<LogEntry>(l.Line) e"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "2024-01-15 10:30:00 INFO:Application started" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("2024-01-15", table[0].ReadValue(0));
        Assert.AreEqual("10:30:00", table[0].ReadValue(1));
        Assert.AreEqual("INFO", table[0].ReadValue(2));
        Assert.AreEqual("Application started", table[0].ReadValue(3));
    }

    /// <summary>
    ///     Tests CSV-like parsing with comma delimiter.
    /// </summary>
    [TestMethod]
    public void Text_Until_CsvStyle_ShouldParseFields()
    {
        var query = (
            "\n"
            + "            text CsvRow { \n"
            + "                Col1: until ',',\n"
            + "                Col2: until ',',\n"
            + "                Col3: rest \n"
            + "            };\n"
            + "            select c.Col1, c.Col2, c.Col3 from #test.lines() l\n"
            + "            cross apply Parse<CsvRow>(l.Line) c"
        );

        var entities = new[]
        {
            new TextEntity { Name = "test.txt", Text = "apple,banana,cherry" },
        };
        var schemaProvider = new TextSchemaProvider(
            new Dictionary<string, IEnumerable<TextEntity>> { { "#test", entities } }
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
        Assert.AreEqual("apple", table[0].ReadValue(0));
        Assert.AreEqual("banana", table[0].ReadValue(1));
        Assert.AreEqual("cherry", table[0].ReadValue(2));
    }

    #endregion
}
