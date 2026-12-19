using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    public readonly record struct WideProjection(int Id, string Label, int? Optional, int Next, int Twice, string Copy);

    [TestMethod]
    public async Task WideTypedRowsSurviveReaderAdvancementDisposalAndReexecution()
    {
        const string sql =
            "select r.Id as Id, r.Label as Label, r.Optional as Optional, r.Id + 1 as Next, r.Id * 2 as Twice, r.Label as Copy from #schema.rows() r";
        var query = InstanceCreator.CompileForTypedExecution<WideProjection>(
            sql,
            Guid.NewGuid().ToString(),
            Provider(new NullableInputs()),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None)
        );
        WideProjection[] expected = [new(0, "zero", null, 1, 0, "zero"), new(7, "other", 9, 8, 14, "other")];
        var first = query.Run().First();
        var rows = query.Run().ToArray();
        var asyncRows = new List<WideProjection>();
        await foreach (var row in query.RunAsync())
            asyncRows.Add(row);
        Assert.AreEqual(expected[0], first);
        CollectionAssert.AreEqual(expected, rows);
        CollectionAssert.AreEqual(expected, asyncRows);
    }

    private sealed class NullableInputs : RowSource<Input>
    {
        public override IEnumerable<IReadOnlyList<Input>> Chunks =>
            [
                [new Input(0)],
                [new Input(7, 9)],
            ];
    }
}
