using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Evaluator;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Converter.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CustomResolverCompilationTests
{
    private const string Sql = "select i.Value as ResolvedValue from #artifact.items() i";

    [TestMethod]
    public void EmptyResolver_ReusesCodeOnlyAfterFreshValidation()
    {
        var provider = new PreparedExecutionTests.Provider(
            new ArtifactSchema("current"),
            new(Guid.NewGuid().ToString(), 0)
        );
        var resolver = new Resolver();
        var options = new CompilationOptions(sourceRuntimeSettingsResolver: resolver);
        var first = InstanceCreator.CompileWithDiagnostics(Sql, "First", provider, new TestsLoggerResolver(), options);
        using var original = first.CompiledQuery;
        Assert.IsTrue(first.Succeeded);
        var entry = InstanceCreator.GetCanonicalExecutionEntryIdentityForTests(first.BuildItems!, provider);
        Assert.AreNotEqual(0, entry);
        var calls = provider.Calls;

        var second = InstanceCreator.CompileWithDiagnostics(
            Sql,
            "Second",
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var current = second.CompiledQuery;
        Assert.IsTrue(second.Succeeded);
        Assert.AreEqual(
            entry,
            InstanceCreator.GetCanonicalExecutionEntryIdentityForTests(second.BuildItems!, provider)
        );
        Assert.IsFalse(InstanceCreator.HasExecutionCompilationCacheEntryForTests(Sql, provider, options));
        Assert.IsGreaterThan(calls, provider.Calls);
        Assert.AreEqual(2, resolver.Calls);
        Assert.AreEqual("current", current!.Run().Single().GetValue<string>(0));
    }

    [TestMethod]
    public void UnversionedProvider_WithCustomResolver_DoesNotCache()
    {
        var provider = new PreparedExecutionTests.Provider(new ArtifactSchema("current"), null);
        var options = new CompilationOptions(sourceRuntimeSettingsResolver: new Resolver());
        var result = InstanceCreator.CompileWithDiagnostics(
            Sql,
            "MissingIdentity",
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var query = result.CompiledQuery;
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, InstanceCreator.GetCanonicalExecutionEntryIdentityForTests(result.BuildItems!, provider));
    }

    [TestMethod]
    public void EmptyResolver_LaterProvidesUndeclaredValuesAndObservesRevision()
    {
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        var provider = new PreparedExecutionTests.Provider(new BoundSchema(), id);
        var resolver = new Resolver();
        var options = new CompilationOptions(sourceRuntimeSettingsResolver: resolver);
        using var first = InstanceCreator.CompileForExecution(
            Sql,
            "First",
            provider,
            new TestsLoggerResolver(),
            options
        );
        resolver.Settings = new Dictionary<string, string> { ["value"] = "changed" };
        using var second = InstanceCreator.CompileForExecution(
            Sql,
            "Second",
            provider,
            new TestsLoggerResolver(),
            options
        );
        var changed = new PreparedExecutionTests.Provider(new ArtifactIntSchema(42), id with { Revision = 1 });
        resolver.Settings = new Dictionary<string, string>();
        using var third = InstanceCreator.CompileForExecution(
            Sql,
            "Third",
            changed,
            new TestsLoggerResolver(),
            options
        );

        Assert.AreEqual("unset", first.Run().Single().GetValue<string>(0));
        Assert.AreEqual("changed", second.Run().Single().GetValue<string>(0));
        Assert.AreEqual(42, third.Run().Single().GetValue<int>(0));
    }

    [TestMethod]
    public async Task ConcurrentEmptyResolvers_BindEachSessionsProviderAndLogger()
    {
        var id = new CompilationDependencyIdentity(Guid.NewGuid().ToString(), 0);
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Execute(id, i))));
        CollectionAssert.AreEqual(new[] { "0", "1", "2", "3" }, results);
    }

    private static string Execute(CompilationDependencyIdentity id, int index)
    {
        var schema = new BoundSchema();
        var provider = new PreparedExecutionTests.Provider(schema, id);
        var logger = new SessionLogger();
        var resolver = new Resolver();
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            "Session" + index,
            provider,
            logger,
            new CompilationOptions(sourceRuntimeSettingsResolver: resolver)
        );
        schema.Fallback = index.ToString();
        var value = query.Run().Single().GetValue<string>(0);
        Assert.AreSame(logger.Session, schema.BoundLogger);
        Assert.AreEqual(1, resolver.Calls);
        return value;
    }

    private sealed class SessionLogger : ILoggerResolver
    {
        public ILogger Session { get; } = new TestsLoggerResolver().ResolveLogger();

        public ILogger ResolveLogger() => Session;

        public ILogger<T> ResolveLogger<T>() => new TestsLoggerResolver().ResolveLogger<T>();
    }

    private sealed class Resolver : ISourceRuntimeSettingsResolver
    {
        internal IReadOnlyDictionary<string, string> Settings { get; set; } = new Dictionary<string, string>();
        internal int Calls { get; private set; }

        public IReadOnlyDictionary<string, string> Resolve(SourceRuntimeSettingsResolutionRequest request)
        {
            Calls++;
            return Settings;
        }
    }

    private sealed class BoundSchema() : SchemaBase("artifact", new MethodsAggregator(new MethodsManager()))
    {
        internal string Fallback { get; set; } = "unset";
        internal ILogger? BoundLogger { get; private set; }

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) => new ArtifactTable(typeof(ArtifactRow), typeof(string));

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        )
        {
            BoundLogger = context.Logger;
            return EnsureSourceType<T, ArtifactRow>(
                name,
                new ArtifactRowSource(context.SourceRuntimeSettings.GetValueOrDefault("value", Fallback))
            );
        }
    }
}
