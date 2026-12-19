using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     BUG PROBE: Text field modifiers 'lower' and 'upper'.
///     Per spec section 5.12: lower/upper are valid text modifiers.
///     Known issue: code generator's GenerateModifierArgs only handles trim/ltrim/rtrim,
///     silently ignoring lower/upper even though parser accepts them.
/// </summary>
[TestClass]
public class BugProbeTextModifierLowerUpperTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    /// <summary>
    ///     BUG: 'lower' modifier on an 'until' field should produce lowercase output.
    ///     Spec 5.12: "lower - Convert to lowercase"
    ///     Expected: The captured text should be lowercased.
    /// </summary>
    [TestMethod]
    public void Text_LowerModifier_ShouldConvertToLowerCase()
    {
        var query = (
            "\n"
            + "            text Data { Key: until ':' lower, Value: rest };\n"
            + "            select d.Key, d.Value from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "1.txt", Text = "HOST:localhost" },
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
        Assert.AreEqual("host", table[0].ReadValue(0)); // Should be lowercased
        Assert.AreEqual("localhost", table[0].ReadValue(1));
    }

    /// <summary>
    ///     BUG: 'upper' modifier on a 'rest' field should produce uppercase output.
    ///     Spec 5.12: "upper - Convert to uppercase"
    ///     Expected: The captured text should be uppercased.
    /// </summary>
    [TestMethod]
    public void Text_UpperModifier_ShouldConvertToUpperCase()
    {
        var query = (
            "\n"
            + "            text Data { Key: until ':', Value: rest upper };\n"
            + "            select d.Key, d.Value from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "1.txt", Text = "host:localhost" },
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
        Assert.AreEqual("host", table[0].ReadValue(0));
        Assert.AreEqual("LOCALHOST", table[0].ReadValue(1)); // Should be uppercased
    }

    /// <summary>
    ///     BUG: 'lower' modifier on 'between' field.
    ///     Spec 5.12: lower applies to "All capture types"
    /// </summary>
    [TestMethod]
    public void Text_LowerModifierOnBetween_ShouldConvertToLowerCase()
    {
        var query = (
            "\n"
            + "            text Data { Value: between '[' ']' lower };\n"
            + "            select d.Value from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "1.txt", Text = "[WARNING]" },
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
        Assert.AreEqual("warning", table[0].ReadValue(0)); // Should be lowercased
    }

    /// <summary>
    ///     BUG: 'upper' modifier on 'chars' field.
    ///     Spec 5.12: upper applies to "All capture types"
    /// </summary>
    [TestMethod]
    public void Text_UpperModifierOnChars_ShouldConvertToUpperCase()
    {
        var query = (
            "\n"
            + "            text Data { Code: chars[3] upper, Rest: rest };\n"
            + "            select d.Code, d.Rest from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            new TextEntity { Name = "1.txt", Text = "abc123" },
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
        Assert.AreEqual("ABC", table[0].ReadValue(0)); // Should be uppercased
        Assert.AreEqual("123", table[0].ReadValue(1));
    }
}
