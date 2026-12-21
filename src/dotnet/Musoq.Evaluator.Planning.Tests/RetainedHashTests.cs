using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.IR.Planning.Cardinality;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[StructLayout(LayoutKind.Sequential, Size = 256)]
public readonly record struct WideValue(int Id, int Value);

public readonly record struct NarrowValue(int Id, int Value, long Tag = 0);

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class RetainedHashTests : BasicEntityTestBase
{
    private const string From = " from #bench.wide() w inner join #bench.thin() n on w.Id=n.Id";
    private const string Both = "select w.Value as A,n.Value as B" + From;

    private static ISchemaColumn[] Columns() =>
        [new SchemaColumn("Id", 0, typeof(int)), new SchemaColumn("Value", 1, typeof(int))];

    private sealed class Source()
        : SinglePassSource<WideValue>(
            Enumerable.Range(0, 20).Select(i => new WideValue(i, i + 100)).ToArray(),
            Columns()
        )
    {
        public bool Ordered { get; init; }
        public bool Filtering { get; init; }
        public bool AcceptPredicate { get; init; }
        public bool Uncertain { get; init; }
        public bool Incomplete { get; init; }
        public int Offers { get; private set; }
        public int Decoded { get; private set; }
        private readonly SinglePassSource<NarrowValue> _thin = new(
            Enumerable.Range(0, 60).Select(i => new NarrowValue(i, i + 200)).ToArray(),
            Columns()
        );

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) => name == "thin" ? _thin : this;

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) =>
            Filtering && name == "wide" ? EnsureSourceType<T, WideValue>(name, new FilterRows(this))
            : name == "thin" ? _thin.GetRowSource<T, TArguments>(name, context, arguments)
            : base.GetRowSource<T, TArguments>(name, context, arguments);

        private sealed class FilterRows(Source source) : RowSource<WideValue>, IInt32ProbeFilterSource
        {
            private Int32ProbeFilter? _filter;

            public bool TryAccept(Int32ProbeFilter filter)
            {
                source.Offers++;
                _filter = filter;
                return true;
            }

            public override IEnumerable<IReadOnlyList<WideValue>> Chunks
            {
                get
                {
                    for (int i = 50; i < 70; i++)
                    {
                        if (_filter != null && !_filter.MayContain(i))
                            continue;
                        source.Decoded++;
                        yield return new[] { new WideValue(i, i + 100) };
                    }
                }
            }
        }

        public override SourcePlanResult TryPlanSource(
            string name,
            SourcePlanRequest request,
            params object?[] parameters
        )
        {
            var count = name == "wide" ? 20 : 60;
            var result =
                AcceptPredicate && request.Predicate != null
                    ? SourcePlanResult.AcceptAll(request)
                    : SourcePlanResult.RejectAll(request);
            return result with
            {
                Cardinality = Uncertain ? CardinalityEstimate.Bounded(0, count, 0.2) : CardinalityEstimate.Exact(count),
                GuaranteedOrder =
                    Ordered && name == "thin"
                        ? [new OrderByExpression(new SourceColumnRef("Id"), OrderDirection.Ascending)]
                        : [],
                Int32ProbeFilterColumn = Filtering ? "Id" : null,
                KeyStatistics =
                    name == "wide" ? SourceKeyStatistics.ForRows<WideValue>("Id", count)
                    : Incomplete ? null
                    : SourceKeyStatistics.ForRows<NarrowValue>("Id", count),
            };
        }
    }

    private QueryInspectionResult Inspect(string sql, Source source) =>
        InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );

    [TestMethod]
    public void FewerWideRowsCostMoreThanThreeTimesAsManyThinRows()
    {
        var inspection = Inspect(Both, new Source());
        Assert.Contains("[build: n.Id]", inspection.PhysicalPlanText);
        Assert.Contains("RetainedHash", inspection.PlanningText);
    }

    [TestMethod]
    public void ProjectedAwayBuildPayloadUsesCounts()
    {
        var inspection = Inspect("select n.Value" + From, new Source());
        Assert.Contains("[build: w.Id]", inspection.PhysicalPlanText);
        Assert.Contains("Dictionary<int, int>", inspection.GeneratedCSharpCode);
    }

    [TestMethod]
    public void SwappingSidesOffersMembershipToTheNewProbeOnly()
    {
        var source = new Source { Filtering = true };
        var inspection = Inspect(Both, source);
        Assert.Contains("Int32ProbeFilter [offer nHash to wRows.Id]", inspection.ExecutionPlanText);
        using var query = InstanceCreator.CompileForExecution(
            Both,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        var actual = query.Run().Select(r => (r.GetValue<int>(0), r.GetValue<int>(1))).ToArray();
        CollectionAssert.AreEquivalent(Enumerable.Range(50, 10).Select(i => (100 + i, 200 + i)).ToArray(), actual);
        Assert.AreEqual(1, source.Offers);
        Assert.AreEqual(10, source.Decoded);
    }

    [TestMethod]
    public void MissingOrUncertainStatisticsRetainTheOriginalDecision()
    {
        var incomplete = Inspect(Both, new Source { Incomplete = true });
        Assert.Contains("[build: w.Id]", incomplete.PhysicalPlanText);
        Assert.Contains("comparable exact", incomplete.PlanningText);
        var uncertain = Inspect(Both, new Source { Uncertain = true });
        Assert.Contains("[build: n.Id]", uncertain.PhysicalPlanText);
        Assert.Contains("comparable exact", uncertain.PlanningText);
    }

    [TestMethod]
    public void ExistingOrderedProbeRetainsPriority()
    {
        const string sql = "select w.Value as A,n.Id as B" + From + " order by n.Id asc";
        var inspection = Inspect(sql, new Source { Ordered = true });
        Assert.Contains("[build: w.Id]", inspection.PhysicalPlanText);
        Assert.Contains("original probe ordering", inspection.PlanningText);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new Source { Ordered = true },
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEqual(
            Enumerable.Range(0, 20).ToArray(),
            query.Run().Select(r => r.GetValue<int>(1)).ToArray()
        );
    }

    [TestMethod]
    public void AcceptedPredicateIsNotAppliedTwice()
    {
        const string sql = Both + " where w.Value >= 100";
        var inspection = Inspect(sql, new Source { AcceptPredicate = true });
        Assert.Contains("20 rows, 20 keys", inspection.PlanningText, inspection.PhysicalPlanText);
        Assert.Contains("[build: n.Id]", inspection.PhysicalPlanText);
    }

    [TestMethod]
    public void ConflictingOrExtremeFactsCannotCauseAnOverflowOrSideChange()
    {
        var fact = new CardinalityFact("a", "SourceEstimate", CardinalityKind.Exact, 20, 20, 20, 1d, "exact");
        var estimate = CardinalityEstimate.Exact(20);
        Assert.IsTrue(RetainedHashBuildAdvisor.HasExactRows([fact], "a", estimate));
        Assert.IsFalse(RetainedHashBuildAdvisor.HasExactRows([fact, fact with { ExactRows = 19 }], "a", estimate));
        Assert.IsFalse(RetainedHashBuildAdvisor.HasExactRows([fact with { Confidence = 0.1 }], "a", estimate));
        var stats = SourceKeyStatistics.ForRows<WideValue>("Id", 20);
        Assert.IsNull(RetainedHashCost.Estimate(long.MaxValue, stats, false, false));
        Assert.IsNull(RetainedHashCost.Estimate(19, stats, false, false));
        Assert.IsNull(
            RetainedHashCost.Estimate(
                20,
                SourceKeyStatistics.ForRows<WideValue>("Id", 1, duplicateKeys: 10),
                false,
                false
            )
        );
        var extreme = new RetainedHashCost(20, 20, 256, long.MaxValue, false);
        Assert.IsFalse(extreme.ClearlyCheaperThan(extreme));
        var reference = SourceKeyStatistics.ForRows<ProbeItem>("Id", 20);
        Assert.AreEqual(IntPtr.Size, reference.InlineRowBytes);
        Assert.AreEqual(4, RetainedHashCost.Estimate(20, stats, false, true)!.SlotBytes);
    }

    [TestMethod]
    public void ArtifactCannotReorderAfterPermissionIsWithdrawn()
    {
        var options = new CompilationOptions();
        var compiled = InstanceCreator.CompileArtifactWithDiagnostics(
            Both,
            Guid.NewGuid().ToString(),
            new Source(),
            LoggerResolver,
            options
        );
        Assert.IsTrue(compiled.Succeeded);
        var changed = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            Both,
            compiled.Artifact!,
            new Source { Incomplete = true },
            LoggerResolver,
            options
        );
        Assert.IsFalse(changed.Succeeded);
        Assert.AreEqual(DiagnosticCode.MQ8002_CompiledArtifactIncompatible, changed.Errors.Single().Code);
    }

    [TestMethod]
    public void SimilarSizesDoNotOverrideThePriorChoice()
    {
        var basis = new RetainedHashCost(20, 20, 16, 100, false);
        Assert.IsFalse((basis with { Bytes = 76 }).ClearlyCheaperThan(basis));
        Assert.IsTrue((basis with { Bytes = 75 }).ClearlyCheaperThan(basis));
    }

    [TestMethod]
    public void TypedRowsPreserveResultsAndExplicitOrder()
    {
        using var query = InstanceCreator.CompileForExecution(
            Both + " order by n.Value desc",
            Guid.NewGuid().ToString(),
            new Source(),
            LoggerResolver,
            TestCompilationOptions
        );
        var actual = query.Run().Select(r => (r.GetValue<int>(0), r.GetValue<int>(1))).ToArray();
        CollectionAssert.AreEqual(Enumerable.Range(0, 20).Reverse().Select(i => (100 + i, 200 + i)).ToArray(), actual);
    }
}
