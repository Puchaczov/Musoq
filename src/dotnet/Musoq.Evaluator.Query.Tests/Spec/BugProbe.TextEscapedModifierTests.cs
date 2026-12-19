using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     BUG PROBE: Text 'between' with 'escaped' modifier.
///     Per spec section 5.4.3: "Handles escape sequences within delimited content"
///     Covers escaped delimiter capture and repeated record continuation.
/// </summary>
[TestClass]
public partial class BugProbeTextEscapedModifierTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    /// <summary>
    ///     BUG: 'between' with 'escaped' should handle escaped delimiters.
    ///     Spec 5.4.3: "Default escape character is backslash (\)"
    ///     Expected: Escaped closing delimiter should be included in captured content.
    ///     Input: "hello \"world\" end" → captured: hello "world" end
    /// </summary>
    [TestMethod]
    public void Text_BetweenEscaped_ShouldHandleEscapedDelimiters()
    {
        var query = (
            "\n"
            + "            text Data { Value: between '\"' '\"' escaped, Rest: rest };\n"
            + "            select d.Value from #test.lines() l\n"
            + "            cross apply Parse<Data>(l.Line) d"
        );

        var entities = new[]
        {
            // The input is: "hello \"world\" end"more
            // Escaped quotes are decoded without terminating the field.
            new TextEntity { Name = "1.txt", Text = "\"hello \\\"world\\\" end\"more" },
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
        Assert.AreEqual("hello \"world\" end", table[0].ReadValue(0));
    }
}
