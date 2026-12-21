using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class SubqueryReuseContractTests : BasicEntityTestBase
{
    private const string All =
        "select r.Value > all (select d.Value from #reuse.lookup() d) as Result from #reuse.items() r";
    private const string Scalar =
        "select (select d.Id from #reuse.lookup() d where d.Value <= r.Value order by d.Value desc take 1) as Result from #reuse.items() r";

    [TestMethod]
    [DataRow(All)]
    [DataRow("select r.Value > all (select d.Value from #reuse.lookup(6l) d) as Result from #reuse.items(8l) r")]
    [DataRow(Scalar)]
    public void StoredArtifact_RequiresTheSameReuseContract(string sql)
    {
        var options = new CompilationOptions();
        var compiled = InstanceCreator.CompileArtifactWithDiagnostics(
            sql,
            Guid.NewGuid().ToString(),
            new ReusableSourceProvider(),
            LoggerResolver,
            options
        );
        Assert.IsTrue(compiled.Succeeded, string.Join("\n", compiled.Diagnostics));
        var compatible = new ReusableSourceProvider();
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            compiled.Artifact!,
            compatible,
            LoggerResolver,
            options
        );
        Assert.IsTrue(loaded.Succeeded, string.Join("\n", loaded.Diagnostics));
        using var executable = loaded.CompiledQuery!;
        Assert.AreEqual(compatible.Outer.Length, executable.Run().Count());
        Assert.AreEqual(1, compatible.Openings);
        foreach (
            var changed in new[]
            {
                new ReusableSourceProvider { Permitted = false },
                new ReusableSourceProvider { Replayable = false },
                new ReusableSourceProvider { ReuseKey = "other" },
            }
        )
        {
            var incompatible = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
                sql,
                compiled.Artifact!,
                changed,
                LoggerResolver,
                options
            );
            using var unexpected = incompatible.CompiledQuery;
            Assert.IsFalse(
                incompatible.Succeeded,
                $"Permission {changed.Permitted}, replayable {changed.Replayable}, key {changed.ReuseKey}"
            );
            Assert.AreEqual(DiagnosticCode.MQ8002_CompiledArtifactIncompatible, incompatible.Errors.Single().Code);
            Assert.AreEqual(0, changed.Openings);
        }
    }

    [TestMethod]
    [DataRow(All)]
    [DataRow("select r.Value > all (select d.Value from #reuse.lookup(6l) d) as Result from #reuse.items(8l) r")]
    [DataRow(Scalar)]
    public void Recompilation_ObservesRevokedPermission(string sql)
    {
        var source = new ReusableSourceProvider();
        var provider = new Provider(() => source);
        var options = new CompilationOptions();
        using var first = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            options
        );
        Assert.AreEqual(source.Outer.Length, first.Run().Count());
        Assert.AreEqual(1, source.Openings);
        source = new ReusableSourceProvider { Permitted = false };
        using var second = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            options
        );
        Assert.AreEqual(source.Outer.Length, second.Run().Count());
        Assert.AreEqual(source.Outer.Length, source.Openings);
    }

    public sealed class Provider(Func<ISchema> getSchema) : ISchemaProvider
    {
        public ISchema GetSchema(string schema) => getSchema();
    }
}
