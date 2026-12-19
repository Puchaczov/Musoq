using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class InterpretationCarrierPruningTests
{
    private const string Query = """
        binary Packet { Size: byte, Items: byte[Size], Tail: byte };
        text Log { Level: until '|', Message: rest };
        select t.Level as Level, Sum(p.Tail::long) as Total, Count(*) as Count
        from #schema.first() r
        cross apply Interpret<Packet>(r.ReadPayload()) p
        cross apply p.Items item
        outer apply TryParse<Log>(r.ReadText()) t
        group by t.Level
        """;

    [TestMethod]
    public void RepeatedParseAndJoin_DuplicateMatchesContributeToEveryGroup()
    {
        const string sql = """
            binary Envelope { N: byte, DataBytes: byte[N] };
            text EventLine { Tag: until '|', Description: rest };
            select t.Tag, Count(*) as Matches, Sum(e.N::long) as Total
            from #schema.first() r cross apply Interpret<Envelope>(r.Payload) e
            cross apply e.DataBytes b cross apply Parse<EventLine>(r.Text) t
            inner join #schema.first() d on r.Text = d.Text
            group by t.Tag order by t.Tag
            """;
        var provider = LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([
            new() { Payload = [0], Text = "malformed" },
            new() { Payload = [2, 1, 2], Text = "A|one" },
            new() { Payload = [1, 7], Text = "A|one" },
            new() { Payload = [2, 3, 5], Text = "B|three" },
        ]);
        VerifyJoinedGroups(sql, provider);
    }

    [TestMethod]
    public void NestedParseAndJoin_DuplicateMatchesContributeToEveryGroup()
    {
        const string sql = """
            binary Header { Num: byte };
            binary Envelope { H: substream[1] as Header exact, N: byte, DataBytes: byte[N] };
            text EventLine { Tag: until '|', Description: rest };
            select t.Tag, Count(*) as Matches, Sum(e.H.Num::long) as Total
            from #schema.first() r cross apply Interpret<Envelope>(r.Payload) e
            cross apply e.DataBytes b cross apply Parse<EventLine>(r.Text) t
            inner join #schema.first() d on r.Text = d.Text
            group by t.Tag order by t.Tag
            """;
        var provider = LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([
            new() { Payload = [7, 0], Text = "malformed" },
            new() { Payload = [2, 2, 1, 2], Text = "A|one" },
            new() { Payload = [1, 1, 7], Text = "A|one" },
            new() { Payload = [2, 2, 3, 5], Text = "B|three" },
        ]);
        VerifyJoinedGroups(sql, provider);
    }

    [TestMethod]
    public void NarrowJoinedProjection_StoresTypedValuesAndPreservesDuplicateKeys()
    {
        const string sql = """
            binary Envelope { N: byte, DataBytes: byte[N] };
            text EventLine { Tag: until '|', Description: rest };
            select t.Tag, Count(*) as Matches
            from #schema.first() r cross apply Interpret<Envelope>(r.Payload) e
            cross apply e.DataBytes b cross apply Parse<EventLine>(r.Text) t
            inner join #schema.first() d on t.Tag = d.Text
            group by t.Tag order by t.Tag
            """;
        var provider = LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([
            new() { Payload = [0], Text = "A" },
            new() { Payload = [0], Text = "A" },
            new() { Payload = [0], Text = "B" },
            new() { Payload = [2, 1, 2], Text = "A|one" },
            new() { Payload = [1, 7], Text = "A|one" },
            new() { Payload = [2, 3, 5], Text = "B|three" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var table = query.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A", 6L], ["B", 2L]);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.Contains("readonly struct Statement1Row0", inspection.GeneratedCSharpCode);
        Assert.Contains("HashJoinBucket<Statement1Row0>", inspection.GeneratedCSharpCode);
    }

    private static void VerifyJoinedGroups(string sql, Musoq.Schema.ISchemaProvider provider)
    {
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var table = query.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["A", 6L, 10L], ["B", 2L, 4L]);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.DoesNotContain("Slot3", inspection.ExecutionPlanText);
        Assert.Contains("producer hash candidate", inspection.PhysicalPlanText);
        Assert.DoesNotContain("StoreTable [statement1 ", inspection.ExecutionPlanText);
        Assert.Contains("HashAdd", inspection.ExecutionPlanText);
        Assert.Contains("HashCapacity", inspection.ExecutionPlanText);
        Assert.DoesNotContain("readonly struct Statement1Row0", inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void RepeatedText_ParsesOnlyNonemptyExpansionsAndTracksInputChanges()
    {
        const string sql = """
            binary Envelope { N: byte, DataBytes: byte[N] };
            text EventLine { Tag: until '|', Description: rest };
            select t.Tag from #schema.first() r cross apply Interpret<Envelope>(r.Payload) e
            cross apply e.DataBytes b cross apply Parse<EventLine>(r.Text) t
            """;
        var provider = LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([
            new() { Payload = [0], Text = "malformed" },
            new() { Payload = [2, 1, 2], Text = "A|one" },
            new() { Payload = [0], Text = "also malformed" },
            new() { Payload = [1, 7], Text = "a|two" },
            new() { Payload = [2, 3, 5], Text = "B|three" },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        for (var run = 0; run < 2; ++run)
        {
            using var table = query.RunTable();
            TableMaterializationTestHelper.AssertRowsInOrder(table, ["A"], ["A"], ["a"], ["B"], ["B"]);
        }
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.Contains("reuse repeated text", inspection.PhysicalPlanText);
        Assert.Contains("PreviousText", inspection.ExecutionPlanText);
        var plan = inspection.ExecutionPlanText;
        var parse = plan.IndexOf("InterpretSource [EventLine.Parse", StringComparison.Ordinal);
        var repeat = plan.IndexOf("Repeat [", StringComparison.Ordinal);
        Assert.IsTrue(parse >= 0 && parse < repeat, plan);
    }

    [TestMethod]
    public void InjectedSource_KeepsRealElementContextsForDownstreamCalls()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Query,
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([new PacketInput()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        Assert.DoesNotContain("Items=Length", inspection.PhysicalPlanText);
    }

    [TestMethod]
    public void PrunedCarriers_UnusedArrayElement_PreservesExpansionAndInterpretationCounts()
    {
        var input = new PacketInput();
        using var query = Compile(input);
        using var table = query.RunTable();

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Level", typeof(string)),
            ("Total", typeof(long?)),
            ("Count", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["INFO", 18L, 2L]);
        Assert.AreEqual(1, input.PayloadCalls);
        Assert.AreEqual(2, input.TextCalls);
        Assert.AreEqual(0, input.VolatileReads);
    }

    [TestMethod]
    public void PrunedCarriers_MalformedText_PreservesTolerantNullExtensionAndMultiplicity()
    {
        var input = new PacketInput { Text = "malformed" };
        using var query = Compile(input);
        using var table = query.RunTable();

        TableMaterializationTestHelper.AssertRowsInOrder(table, [null, 18L, 2L]);
        Assert.AreEqual(1, input.PayloadCalls);
        Assert.AreEqual(2, input.TextCalls);
    }

    [TestMethod]
    public void TolerantParse_ArgumentThrowsNonParseException_PropagatesFailure()
    {
        var input = new PacketInput { ThrowText = true };
        using var query = Compile(input);
        var table = query.Run();

        var exception = Assert.Throws<QueryExecutionException>(() => table.ToTestTable());
        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
        Assert.AreEqual("Text argument failed", exception.InnerException.Message);
        Assert.AreEqual(1, input.TextCalls);
    }

    private static CompiledQuery Compile(PacketInput input) =>
        InstanceCreator.CompileForExecution(
            Query,
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<PacketInput, PacketLibrary>([input]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );

    public sealed class PacketInput
    {
        public byte[] Payload { get; init; } = [2, 7, 8, 9];
        public string Text { get; init; } = "INFO|ready";
        public bool ThrowText { get; init; }
        public int PayloadCalls;
        public int TextCalls;
        public int VolatileReads;

        [NonDeterministic]
        public int Unused => ++VolatileReads;
    }

    public sealed class PacketLibrary : LibraryBase
    {
        [BindableMethod]
        [NonDeterministic]
        public byte[] ReadPayload([InjectSpecificSource(typeof(PacketInput))] PacketInput input)
        {
            input.PayloadCalls++;
            return input.Payload;
        }

        [BindableMethod]
        [NonDeterministic]
        public string ReadText([InjectSpecificSource(typeof(PacketInput))] PacketInput input)
        {
            input.TextCalls++;
            if (input.ThrowText)
                throw new InvalidOperationException("Text argument failed");
            return input.Text;
        }
    }
}
