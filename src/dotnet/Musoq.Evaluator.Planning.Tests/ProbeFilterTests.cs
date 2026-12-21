using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

public sealed record ProbeItem(int Id, int? ServiceId, string Body);

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class ProbeFilterTests : BasicEntityTestBase
{
    private const string Sql =
        "select e.Id as EventId,e.Body as Body,s.Body as Name from #bench.events() e inner join #bench.services() s on e.ServiceId=s.Id";

    private sealed class Source : SinglePassSource<ProbeItem>
    {
        public Source()
            : base(
                [],
                new SchemaColumn("Id", 0, typeof(int)),
                new SchemaColumn("ServiceId", 1, typeof(int?)),
                new SchemaColumn("Body", 2, typeof(string))
            ) { }

        public string Column { get; init; } = "ServiceId";
        public int Decoded;
        public int Offers;
        public bool Started { get; init; }
        public bool FailOffer { get; init; }
        public Action? OnProbe { get; init; }
        public bool Enabled { get; init; } = true;
        public bool Decline { get; init; }
        public Int32ProbeFilter? LastFilter { get; set; }

        public override SourcePlanResult TryPlanSource(
            string name,
            SourcePlanRequest request,
            params object?[] parameters
        ) =>
            SourcePlanResult.RejectAll(request) with
            {
                Int32ProbeFilterColumn = Enabled && name == "events" ? Column : null,
            };

        public Func<IEnumerable<int>> Build { get; set; } = () => [2, 2];

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) => EnsureSourceType<T, ProbeItem>(name, name == "events" ? new Events(this) : new Services(this));

        private sealed class Services(Source owner) : RowSource<ProbeItem>
        {
            public override IEnumerable<IReadOnlyList<ProbeItem>> Chunks
            {
                get
                {
                    int id = 0;
                    foreach (var key in owner.Build())
                        yield return new[] { new ProbeItem(key, ++id, "service" + id) };
                }
            }
        }

        private sealed class Events(Source owner) : RowSource<ProbeItem>, IInt32ProbeFilterSource
        {
            private Int32ProbeFilter? _filter;

            public bool TryAccept(Int32ProbeFilter filter)
            {
                Interlocked.Increment(ref owner.Offers);
                owner.LastFilter = filter;
                if (owner.FailOffer)
                    throw new InvalidOperationException("offer failure");
                if (owner.Decline || owner.Started)
                    return false;
                _filter = filter;
                return true;
            }

            public override IEnumerable<IReadOnlyList<ProbeItem>> Chunks
            {
                get
                {
                    owner.OnProbe?.Invoke();
                    int?[] keys = [1, 2, 2, 3, null];
                    for (int i = 0; i < keys.Length; i++)
                    {
                        if (_filter != null && !_filter.MayContain(_filter.ColumnName == "Id" ? i + 1 : keys[i]))
                            continue;
                        Interlocked.Increment(ref owner.Decoded);
                        yield return new[] { new ProbeItem(i + 1, keys[i], "body" + (i + 1)) };
                    }
                }
            }
        }
    }

    [TestMethod]
    public void CompletedHashRejectsMissesAndExpandsDuplicates()
    {
        var source = new Source();
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        var actual = query
            .Run()
            .Select(r => (r.GetValue<int>(0), r.GetValue<string>(1), r.GetValue<string>(2)))
            .ToArray();
        CollectionAssert.AreEquivalent(
            new[]
            {
                (2, "body2", "service1"),
                (2, "body2", "service2"),
                (3, "body3", "service1"),
                (3, "body3", "service2"),
            },
            actual
        );
        Assert.AreEqual(1, source.Offers);
        Assert.AreEqual(2, source.Decoded);
    }

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(true, true, false)]
    [DataRow(true, false, true)]
    public void UnsafeDeclinedAndAlreadyStartedSourcesKeepEveryDecode(bool enabled, bool decline, bool started)
    {
        var source = new Source
        {
            Enabled = enabled,
            Decline = decline,
            Started = started,
        };
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.AreEqual(4, query.Run().Count());
        Assert.AreEqual(enabled ? 1 : 0, source.Offers);
        Assert.AreEqual(5, source.Decoded);
        Assert.IsTrue(source.LastFilter?.MayContain(null) ?? true);
    }

    [TestMethod]
    public void MissingOrIncompleteBuildNeverRejectsRows()
    {
        static IEnumerable<int> Fail()
        {
            yield return 2;
            throw new InvalidOperationException("partial build");
        }
        var source = new Source { Build = Fail };
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("partial build", Assert.Throws<Exception>(() => query.Run().ToArray()).ToString());
        Assert.AreEqual(0, source.Offers);
        source.Build = () => [];
        Assert.AreEqual(0, query.Run().Count());
        Assert.AreEqual(1, source.Offers);
        Assert.AreEqual(0, source.Decoded);
        source.Build = () => Enumerable.Range(0, 4097);
        Assert.AreEqual(4, query.Run().Count());
        Assert.AreEqual(1, source.Offers);
        Assert.AreEqual(5, source.Decoded);
    }

    [TestMethod]
    public void ResidualStillRunsForEachEqualPair()
    {
        var source = new Source();
        using var query = InstanceCreator.CompileForExecution(
            Sql + " and e.Id > s.ServiceId",
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEquivalent(new[] { 2, 3, 3 }, query.Run().Select(r => r.GetValue<int>(0)).ToArray());
        Assert.AreEqual(2, source.Decoded);
    }

    [TestMethod]
    public void CancellationAndDisposalExpireMembership()
    {
        using var cancel = new CancellationTokenSource();
        var source = new Source { OnProbe = cancel.Cancel };
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Throws<OperationCanceledException>(() => query.Run(cancel.Token).ToArray());
        Assert.IsTrue(source.LastFilter!.MayContain(1));
        using (var reader = query.Run().GetEnumerator())
            Assert.IsTrue(reader.MoveNext());
        Assert.IsTrue(source.LastFilter!.MayContain(1));
        Assert.AreEqual(2, source.Offers);
    }

    [TestMethod]
    public void FailedOfferExpiresMembershipAndPreservesDiagnostics()
    {
        var source = new Source { FailOffer = true };
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("offer failure", Assert.Throws<Exception>(() => query.Run().ToArray()).ToString());
        Assert.IsTrue(source.LastFilter!.MayContain(1));
        Assert.AreEqual(0, source.Decoded);
    }

    [TestMethod]
    public async Task ConcurrentActivationsUseDifferentBuilds()
    {
        var key = new AsyncLocal<int>();
        var source = new Source { Build = () => [key.Value] };
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        int[] Read(int k)
        {
            key.Value = k;
            return query.Run().Select(r => r.GetValue<int>(0)).Order().ToArray();
        }
        var runs = await Task.WhenAll(Task.Run(() => Read(2)), Task.Run(() => Read(3)));
        CollectionAssert.AreEqual(new[] { 2, 3 }, runs[0]);
        CollectionAssert.AreEqual(new[] { 4 }, runs[1]);
        Assert.AreEqual(2, source.Offers);
        Assert.AreEqual(3, source.Decoded);
    }

    [TestMethod]
    public void NonNullableProbeRetainsBothBuildMatches()
    {
        var source = new Source { Column = "Id" };
        var sql = Sql.Replace("e.ServiceId=s.Id", "e.Id=s.Id", StringComparison.Ordinal);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEqual(new[] { 2, 2 }, query.Run().Select(r => r.GetValue<int>(0)).ToArray());
        Assert.AreEqual(1, source.Decoded);
        Assert.AreEqual(1, source.Offers);
    }

    [TestMethod]
    public void SlicesCannotMoveAcrossMembership()
    {
        var plan = SourcePlanResult.RejectAll(new SourcePlanRequest { Identity = SourceIdentity.Empty });
        Assert.IsFalse(ProbeFilterSelection.Unsliced(plan with { AcceptedSkip = 1 }));
        Assert.IsFalse(ProbeFilterSelection.Unsliced(plan with { ResidualTake = 1 }));
        Assert.IsFalse(
            ProbeFilterSelection.Unsliced(plan with { ExecutionPlan = plan.ExecutionPlan with { AcceptedTake = 1 } })
        );
    }

    [TestMethod]
    public void OuterAndCompositeKeysDoNotOfferMembership()
    {
        foreach (
            var sql in new[]
            {
                Sql.Replace("inner join", "left outer join", StringComparison.Ordinal),
                Sql + " and e.Body=s.Body",
            }
        )
        {
            var inspection = InstanceCreator.CompileForInspection(
                sql,
                Guid.NewGuid().ToString(),
                new Source(),
                LoggerResolver,
                TestCompilationOptions
            );
            Assert.IsFalse(inspection.GeneratedCSharpCode.Contains("Int32ProbeFilter", StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public void ArtifactBindsPermissionAndUsesFreshBuildKeys()
    {
        var options = new CompilationOptions();
        var compiled = InstanceCreator.CompileArtifactWithDiagnostics(
            Sql,
            Guid.NewGuid().ToString(),
            new Source(),
            LoggerResolver,
            options
        );
        Assert.IsTrue(compiled.Succeeded);
        var source = new Source { Build = () => [3] };
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            Sql,
            compiled.Artifact!,
            source,
            LoggerResolver,
            options
        );
        Assert.IsTrue(loaded.Succeeded);
        using var query = loaded.CompiledQuery!;
        Assert.AreEqual(4, query.Run().Single().GetValue<int>(0));
        Assert.AreEqual(1, source.Decoded);
        var changed = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            Sql,
            compiled.Artifact!,
            new Source { Enabled = false },
            LoggerResolver,
            options
        );
        Assert.IsFalse(changed.Succeeded);
        Assert.AreEqual(DiagnosticCode.MQ8002_CompiledArtifactIncompatible, changed.Errors.Single().Code);
    }

    [TestMethod]
    public void ProbeOfferIsVisibleInExecutionPlan()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Sql,
            Guid.NewGuid().ToString(),
            new Source(),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("Int32ProbeFilter", inspection.ExecutionPlanText);
        Assert.Contains("Int32ProbeFilter.Offer(", inspection.GeneratedCSharpCode, inspection.GeneratedCSharpCode);
    }
}
