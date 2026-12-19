using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PreparedExecutionTests
{
    private const string Sql = "select i.Value as V from #artifact.items() i";

    public sealed class Provider(ISchema schema, CompilationDependencyIdentity? identity)
        : ICompilationDependencyProvider
    {
        private int _calls;
        public CompilationDependencyIdentity? CompilationIdentity { get; set; } = identity;
        public int Calls => Volatile.Read(ref _calls);

        public ISchema GetSchema(string name)
        {
            Interlocked.Increment(ref _calls);
            return schema;
        }
    }

    private static CompiledQuery Compile(Provider provider, string sql = Sql) =>
        InstanceCreator.CompileForExecution(sql, Guid.NewGuid().ToString(), provider, new TestsLoggerResolver());

    [TestMethod]
    public void ExactHit_BypassesMetadataAndBindsCurrentData()
    {
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        var original = new Provider(new ArtifactSchema("before"), id);
        using var first = Compile(original);
        Assert.IsGreaterThan(0, original.Calls);
        var replacement = new Provider(new ArtifactSchema("after"), id);
        using var second = Compile(replacement);
        Assert.AreEqual(0, replacement.Calls);
        Assert.AreEqual("after", second.Run().Single().GetValue<string>(0));
        Assert.AreEqual("before", first.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    public void DependencyMutation_ReplansBeforeReusingAnyCode()
    {
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        using var first = Compile(new Provider(new ArtifactSchema("before"), id));
        var replacement = new Provider(new ArtifactIntSchema(42), id with { Revision = 1 });
        using var second = Compile(replacement);
        Assert.IsGreaterThan(0, replacement.Calls);
        Assert.AreEqual(42, second.Run().Single().GetValue<int>(0));
        var unrelated = new Provider(new ArtifactSchema("other"), new(Guid.NewGuid().ToString(), 0));
        using var third = Compile(unrelated);
        Assert.IsGreaterThan(0, unrelated.Calls);
        Assert.AreEqual("other", third.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    [DataRow(null, 0)]
    [DataRow("", 1)]
    [DataRow("unstable", -1)]
    public void MissingOrInvalidIdentity_Revalidates(string? scope, int revision)
    {
        var provider = new Provider(new ArtifactSchema("current"), scope is null ? null : new(scope, revision));
        using var first = Compile(provider);
        var calls = provider.Calls;
        using var second = Compile(provider);
        Assert.IsGreaterThan(calls, provider.Calls);
    }

    [TestMethod]
    public async Task ExactFlight_PreparesOnceAndReturnsIndependentQueries()
    {
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        var providers = Enumerable
            .Range(0, 6)
            .Select(i => new Provider(new ArtifactSchema(i.ToString()), id))
            .ToArray();
        var queries = await Task.WhenAll(providers.Select(p => Task.Run(() => Compile(p))));
        try
        {
            Assert.AreEqual(1, providers.Count(p => p.Calls != 0));
            for (var i = 0; i < queries.Length; i++)
                Assert.AreEqual(i.ToString(), queries[i].Run().Single().GetValue<string>(0));
        }
        finally
        {
            foreach (var q in queries)
                q.Dispose();
        }
    }

    [TestMethod]
    public void ExactHit_UsesFreshParametersAndOptionChangesRevalidate()
    {
        const string sql = "param (n: int) select $n as Number, i.Value as V from #artifact.items() i";
        var provider = new Provider(new ArtifactSchema("abc"), new(Guid.NewGuid().ToString(), 1));
        using var first = Compile(provider, sql);
        var calls = provider.Calls;
        using var second = Compile(provider, sql);
        Assert.AreEqual(calls, provider.Calls);
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            first.TypedParameters,
            first.ParameterDefinitions,
            "n",
            1
        );
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            second.TypedParameters,
            second.ParameterDefinitions,
            "n",
            2
        );
        Assert.AreEqual(2, second.Run().Single().GetValue<int>(0));
        Assert.AreEqual(1, first.Run().Single().GetValue<int>(0));
        calls = provider.Calls;
        using var withHints = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions().WithQueryIntentHints()
        );
        Assert.IsGreaterThan(calls, provider.Calls);
    }

    [TestMethod]
    public void ExactAlias_ReusesItsOwnBindingsAfterCanonicalLookup()
    {
        var provider = new Provider(new ArtifactSchema("abc"), new(Guid.NewGuid().ToString(), 1));
        using var first = Compile(provider);
        using var second = Compile(provider, Sql + " ");
        var calls = provider.Calls;
        using var third = Compile(provider, Sql + " ");
        Assert.AreEqual(calls, provider.Calls);
        Assert.AreEqual("abc", third.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    public void ExactHit_ChecksCancellationBeforeOpeningTheProvider()
    {
        var provider = new Provider(new ArtifactSchema("abc"), new(Guid.NewGuid().ToString(), 1));
        using var first = Compile(provider);
        var calls = provider.Calls;
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            InstanceCreator.CompileForExecution(
                Sql,
                Guid.NewGuid().ToString(),
                provider,
                new TestsLoggerResolver(),
                cancellation.Token
            )
        );
        using var next = Compile(provider);
        Assert.AreEqual(calls, provider.Calls);
        Assert.AreEqual("abc", next.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    public void ExactAliases_RespectCapacityWithoutRetiringSharedCode()
    {
        using var limit = InstanceCreator.SetExecutionCompilationCacheLimitForTests(1);
        var provider = new Provider(new ArtifactSchema("abc"), new(Guid.NewGuid().ToString(), 1));
        using var first = Compile(provider);
        using var second = Compile(provider, Sql + " ");
        var calls = provider.Calls;
        using var third = Compile(provider, Sql + " ");
        Assert.AreEqual(calls, provider.Calls);
        Assert.IsFalse(
            InstanceCreator.HasExecutionCompilationCacheEntryForTests(Sql, provider, new CompilationOptions())
        );
        Assert.AreEqual("abc", first.Run().Single().GetValue<string>(0));
        Assert.AreEqual("abc", third.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    public void Eviction_RemovesPreparationAndPreservesAnActiveReader()
    {
        using var limit = InstanceCreator.SetExecutionCompilationCacheLimitForTests(1);
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        var provider = new Provider(new ArtifactSchema("abc"), id);
        using var first = Compile(provider);
        using var another = Compile(provider, "select i.Value as Different from #artifact.items() i");
        var calls = provider.Calls;
        using var last = Compile(provider);
        Assert.IsGreaterThan(calls, provider.Calls);
        Assert.AreEqual("abc", first.Run().Single().GetValue<string>(0));
    }
}
