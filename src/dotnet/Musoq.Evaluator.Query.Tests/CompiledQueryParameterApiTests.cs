using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

[TestClass]
public class CompiledQueryParameterApiTests
{
    [TestMethod]
    public void TypedParameters_ShouldCaptureNativeSlotsForTheRunnable()
    {
        var runnable = new ParameterizedRunnable();
        using var query = new CompiledQuery(runnable);
        query.TypedParameters.Set("author", "Ada");
        using var result = query.RunTable(CancellationToken.None);

        Assert.AreEqual(1, query.TypedParameters.Count);
        Assert.AreEqual("Ada", runnable.TypedParameters.GetRequired<string>("author"));
    }

    [TestMethod]
    public void ParameterDefinitions_ShouldExposeRequiredParameters()
    {
        var runnable = new ParameterizedRunnable();
        runnable.ParameterDefinitions.Add(new ScriptParameterDefinition("author", typeof(string), false, null));
        runnable.ParameterDefinitions.Add(new ScriptParameterDefinition("limit", typeof(int), true, 100));

        var query = new CompiledQuery(runnable);

        Assert.HasCount(2, query.ParameterDefinitions);
        Assert.HasCount(1, query.RequiredParameters);
        Assert.AreEqual("author", query.RequiredParameters[0].Name);
        Assert.AreSame(query.ParameterDefinitions, query.ParameterDefinitions);
        Assert.AreSame(query.RequiredParameters, query.RequiredParameters);
    }

    [TestMethod]
    public void ParameterDefinitions_WhenRunnableMetadataChangesAfterConstruction_ShouldExposeSnapshot()
    {
        var runnable = new ParameterizedRunnable();
        runnable.ParameterDefinitions.Add(new ScriptParameterDefinition("author", typeof(string), false, null));
        var query = new CompiledQuery(runnable);

        runnable.ParameterDefinitions.Add(new ScriptParameterDefinition("limit", typeof(int), true, 100));

        Assert.HasCount(1, query.ParameterDefinitions);
        Assert.HasCount(1, query.RequiredParameters);
        Assert.AreEqual("author", query.RequiredParameters[0].Name);
    }

    [TestMethod]
    public void ParameterDefinitions_WhenRunnableIsNotParameterized_ShouldExposeEmptyMetadata()
    {
        var query = new CompiledQuery(new PlainRunnable());

        Assert.IsEmpty(query.ParameterDefinitions);
        Assert.IsEmpty(query.RequiredParameters);
    }

    private sealed class ParameterizedRunnable : IRowRunnable, IParameterizedRunnable, ITypedParameterizedRunnable
    {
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

        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public List<ScriptParameterDefinition> ParameterDefinitions { get; } = [];

        IReadOnlyList<ScriptParameterDefinition> IParameterizedRunnable.ParameterDefinitions => ParameterDefinitions;

        IReadOnlyList<ScriptParameterContract> IParameterizedRunnable.ParameterContracts =>
            ParameterDefinitions.Select(static definition => definition.Contract).ToArray();

        public event QueryPhaseEventHandler PhaseChanged
        {
            add { }
            remove { }
        }

        public event DataSourceEventHandler DataSourceProgress
        {
            add { }
            remove { }
        }

        public ResultColumns ResultColumns { get; } = new();

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            var token = context.CancellationToken;
            TypedParameters = context.TypedParameters;
            return [];
        }
    }

    private sealed class PlainRunnable : IRowRunnable
    {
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

        public event QueryPhaseEventHandler PhaseChanged
        {
            add { }
            remove { }
        }

        public event DataSourceEventHandler DataSourceProgress
        {
            add { }
            remove { }
        }

        public ResultColumns ResultColumns { get; } = new();

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            var token = context.CancellationToken;
            return [];
        }
    }

    private sealed class ThrowingSchemaProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema)
        {
            throw new NotSupportedException("This runnable is metadata-only in these tests.");
        }
    }
}
