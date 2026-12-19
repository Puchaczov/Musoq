using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.CompilerServices;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests.Architecture;

[TestClass]
public sealed class ResidualRuntimeContractCharacterizationTests
{
    [TestMethod]
    public async Task SynchronousRowRunnable_RunAsync_ShouldPreserveTheSynchronousResultContract()
    {
        var runnable = new CharacterizationRunnable();

        using var query = new CompiledQuery(runnable);
        var rows = query.RunAsync();
        Assert.AreEqual(0, runnable.RunCount);
        var result = await rows.ToTestTableAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(1, runnable.RunCount);
    }

    [TestMethod]
    public void RuntimeEnvironment_References_ShouldBeReturnedAsIndependentArrays()
    {
        using var environment = new EvaluatorRuntimeEnvironment();

        var first = environment.References;
        var second = environment.References;

        Assert.AreNotSame(first, second);
        CollectionAssert.AreEqual(first, second);
    }

    private sealed class CharacterizationRunnable : IRowRunnable
    {
        public int RunCount { get; private set; }

        public ISchemaProvider Provider { get; set; } = new ThrowingSchemaProvider();

        public IReadOnlyDictionary<
            string,
            IReadOnlyDictionary<string, string>
        > SourceRuntimeSettingsBySourceContextId { get; set; } =
            new Dictionary<string, IReadOnlyDictionary<string, string>>();

        public IReadOnlyDictionary<
            string,
            IReadOnlyList<SourceRuntimeSettingDescription>
        > SourceRuntimeSettingDescriptionsBySourceContextId { get; set; } =
            new Dictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>();

        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; } =
            new Dictionary<string, SourceExecutionPlan>();

        public ILogger Logger { get; set; } = new NullLogger<object>();

        public event QueryPhaseEventHandler? PhaseChanged
        {
            add { }
            remove { }
        }

        public event DataSourceEventHandler? DataSourceProgress
        {
            add { }
            remove { }
        }

        public ResultColumns ResultColumns { get; } = new();

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            var token = context.CancellationToken;
            RunCount++;
            return [];
        }
    }

    private sealed class ThrowingSchemaProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema)
        {
            throw new NotSupportedException("This runnable does not expose a schema.");
        }
    }
}
