using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Abstractions;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;

namespace Musoq.Converter.Tests;

public partial class QueryInspectionTests
{
    private const string CorrelatedPlanningDiagnosticQuery =
        "select case when o.Name = 'x' then (select i.Name from #planning.items() i where i.Value > o.Value) "
        + "else 'none' end from #planning.items() o";

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void QueryIntentHints_PreserveDatasourcePlanningAndDoNotOpenRows(bool acceptPlan)
    {
        const string query = "select p.Name from #planning.items() p where p.Value >= 1 take 1";
        SourcePlanResult Plan(SourcePlanRequest request) =>
            acceptPlan
                ? SourcePlanResult.AcceptAll(request)
                : SourcePlanResult.RejectAll(request) with
                {
                    Diagnostics = [OptimizationDiagnostic.Warning("test declines pushdown")],
                };

        var withoutHints = new PlanningSchemaProvider(Plan);
        var withHints = new PlanningSchemaProvider(Plan);
        var options = new CompilationOptions().WithQueryIntentHints();
        const string assembly = nameof(QueryIntentHints_PreserveDatasourcePlanningAndDoNotOpenRows);
        var baseline = InstanceCreator.CompileForInspection(query, assembly, withoutHints, _loggerResolver);
        var candidate = InstanceCreator.CompileForInspection(query, assembly, withHints, _loggerResolver, options);

        Assert.AreEqual(1, withoutHints.DescribeCount);
        Assert.AreEqual(withoutHints.DescribeCount, withHints.DescribeCount);
        Assert.HasCount(1, withoutHints.Requests);
        Assert.HasCount(1, withHints.Requests);
        Assert.AreEqual(withoutHints.Requests.Single().Identity, withHints.Requests.Single().Identity);
        Assert.AreEqual(withoutHints.Requests.Single().Take, withHints.Requests.Single().Take);
        Assert.IsEmpty(withoutHints.ExecutionPlans);
        Assert.IsEmpty(withHints.ExecutionPlans);
        Assert.AreEqual(baseline.PlanningText, candidate.PlanningText);
        Assert.AreEqual(baseline.ExecutionPlanText, candidate.ExecutionPlanText);
        Assert.AreEqual(baseline.GeneratedCSharpCode, candidate.GeneratedCSharpCode);
        CollectionAssert.AreEqual(
            baseline.Warnings.Select(warning => (warning.Code, warning.Message, warning.Span)).ToArray(),
            candidate.Warnings.Select(warning => (warning.Code, warning.Message, warning.Span)).ToArray()
        );
        Assert.AreEqual(
            "unorderedTake",
            candidate.Diagnostics.Single(diagnostic => diagnostic.Severity == DiagnosticSeverity.Hint).Arguments["rule"]
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenSourceAcceptsSourceLocalOrderSkipTake_ShouldReportAcceptedPlan()
    {
        var provider = new PlanningSchemaProvider(static request => SourcePlanResult.AcceptAll(request));
        var result = Inspect("select p.Name from #planning.items() p order by p.Name desc skip 1 take 2", provider);

        var requests = provider.Requests.ToArray();
        Assert.AreEqual(1, requests.Length);
        var request = requests[0];

        Assert.AreEqual(1, request.OrderBy.Count);
        Assert.AreEqual(OrderDirection.Descending, request.OrderBy[0].Direction);
        Assert.AreEqual("Name", request.OrderBy[0].Column.Name);
        Assert.AreEqual(1, request.Skip);
        Assert.AreEqual(2, request.Take);
        Assert.AreEqual(1, provider.DescribeCount);
        Assert.Contains("source plan requested: columns=[Name], orderBy=1, skip=1, take=2", result.PlanningText);
        Assert.Contains("source plan accepted: columns=[Name], orderBy=1, skip=1, take=2", result.PlanningText);
        Assert.Contains("source plan residual: orderBy=0, skip=null, take=null", result.PlanningText);
        Assert.Contains("SourcePlanning [SourcePlan]", result.PlanningText);
        Assert.IsFalse(
            result.Warnings.Any(static warning => warning.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenSourceReportsCardinalityAndDiagnostics_ShouldReportThem()
    {
        var provider = new PlanningSchemaProvider(static request =>
        {
            var rejected = SourcePlanResult.RejectAll(request);
            return rejected with
            {
                Cardinality = CardinalityEstimate.Exact(42, "test source knows its row count"),
                Diagnostics =
                [
                    OptimizationDiagnostic.Info("source estimate is exact"),
                    OptimizationDiagnostic.Warning("source declined ordering"),
                ],
            };
        });
        var result = Inspect("select p.Name from #planning.items() p", provider);

        Assert.Contains(
            "source plan cardinality: Exact, exact=42, lower=42, upper=42, confidence=1, reason=test source knows its row count",
            result.PlanningText
        );
        Assert.Contains("source plan diagnostic [TryPlanSource]: Info - source estimate is exact", result.PlanningText);
        Assert.Contains(
            "source plan diagnostic [TryPlanSource]: Warning - source declined ordering",
            result.PlanningText
        );
        Assert.IsTrue(
            result.Warnings.Any(static warning => warning.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenSourceReportsOptimizationWarning_ShouldExposeSourceWarning()
    {
        const string query = "select p.Name from #planning.items() p";
        const string source = "#planning.items()";
        var provider = new PlanningSchemaProvider(static request =>
        {
            var rejected = SourcePlanResult.RejectAll(request);
            return rejected with { Diagnostics = [OptimizationDiagnostic.Warning("source declined ordering")] };
        });
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );

        var warning = result.Warnings.Single(item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning);

        Assert.IsTrue(result.Succeeded);
        using var compiled = result.CompiledQuery;
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("Source optimization warning", warning.Message);
        Assert.Contains("source declined ordering", warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(source, StringComparison.Ordinal), source.Length), warning.Span);
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenSourceReportsWarningAndLeavesResidualWork_ShouldExposeSourceWarningOnly()
    {
        var provider = new PlanningSchemaProvider(static request =>
        {
            var rejected = SourcePlanResult.RejectAll(request);
            return rejected with
            {
                Diagnostics = [OptimizationDiagnostic.Warning("source-specific reason for declined ordering")],
            };
        });
        var result = InstanceCreator.CompileWithDiagnostics(
            "select p.Name from #planning.items() p order by p.Name take 1",
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );

        var warning = result.Warnings.Single(item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning);

        Assert.IsTrue(result.Succeeded);
        Assert.Contains("source-specific reason for declined ordering", warning.Message);
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenSourceReportsOnlyOptimizationInfo_ShouldNotExposeFallbackWarning()
    {
        var provider = new PlanningSchemaProvider(static request =>
        {
            var rejected = SourcePlanResult.RejectAll(request);
            return rejected with { Diagnostics = [OptimizationDiagnostic.Info("source estimate is exact")] };
        });
        var result = InstanceCreator.CompileWithDiagnostics(
            "select p.Name from #planning.items() p",
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );

        Assert.IsTrue(result.Succeeded);
        Assert.IsFalse(result.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenCorrelatedSourceReportsWarning_PreservesTheInnerInvocation()
    {
        const string innerSource = "#planning.items()";
        var provider = new PlanningSchemaProvider(static request =>
            SourcePlanResult.RejectAll(request) with
            {
                Diagnostics =
                    request.Identity.Alias == "i" ? [OptimizationDiagnostic.Warning("Inner scan warning.")] : [],
            }
        );

        var result = InstanceCreator.CompileWithDiagnostics(
            CorrelatedPlanningDiagnosticQuery,
            nameof(CompileWithDiagnostics_WhenCorrelatedSourceReportsWarning_PreservesTheInnerInvocation),
            provider,
            _loggerResolver
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.HasCount(1, result.Warnings, string.Join(" | ", result.Diagnostics));
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5013_SourceContractWarning, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("Inner scan warning.", warning.Message);
        Assert.AreEqual(
            new TextSpan(
                CorrelatedPlanningDiagnosticQuery.IndexOf(innerSource, StringComparison.Ordinal),
                innerSource.Length
            ),
            warning.Span
        );
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenCorrelatedSourceReportsContractError_RejectsCompilation()
    {
        const string innerSource = "#planning.items()";
        var provider = new PlanningSchemaProvider(static request =>
            SourcePlanResult.RejectAll(request) with
            {
                ContractDiagnostics =
                    request.Identity.Alias == "i"
                        ? [SourceContractDiagnostic.Error("Inner scan contract error.", "InnerContract")]
                        : [],
            }
        );

        var result = InstanceCreator.CompileWithDiagnostics(
            CorrelatedPlanningDiagnosticQuery,
            nameof(CompileWithDiagnostics_WhenCorrelatedSourceReportsContractError_RejectsCompilation),
            provider,
            _loggerResolver
        );

        Assert.IsFalse(result.Succeeded, string.Join(" | ", result.Diagnostics));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3071_SourceContractError, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.AreEqual(
            new TextSpan(
                CorrelatedPlanningDiagnosticQuery.IndexOf(innerSource, StringComparison.Ordinal),
                innerSource.Length
            ),
            error.Span
        );
        Assert.Contains("Inner scan contract error.", error.Message);
        Assert.Contains("sourceCode=InnerContract", error.Message);
        Assert.Contains("origin=TryPlanSource", error.Message);
    }

    [TestMethod]
    [DataRow(SourceContractDiagnosticSeverity.Warning)]
    [DataRow(SourceContractDiagnosticSeverity.Info)]
    public void CompileWithDiagnostics_WhenSourceReportsGeneralContractAdvice_UsesItsInvocation(
        SourceContractDiagnosticSeverity severity
    )
    {
        const string query = "select p.Name from #planning.items() p";
        const string source = "#planning.items()";
        var provider = new PlanningSchemaProvider(request =>
            SourcePlanResult.RejectAll(request) with
            {
                ContractDiagnostics =
                [
                    new SourceContractDiagnostic(severity, "Provider contract advisory.", "TestContract"),
                ],
            }
        );
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(CompileWithDiagnostics_WhenSourceReportsGeneralContractAdvice_UsesItsInvocation),
            provider,
            _loggerResolver
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        if (severity == SourceContractDiagnosticSeverity.Info)
        {
            Assert.IsEmpty(result.Diagnostics);
            return;
        }

        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5013_SourceContractWarning, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("Provider contract advisory.", warning.Message);
        Assert.Contains("sourceCode=TestContract", warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(source, StringComparison.Ordinal), source.Length), warning.Span);
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenCorrelatedSourceReportsOnlyInfo_RemainsQuiet()
    {
        var provider = new PlanningSchemaProvider(static request =>
            SourcePlanResult.RejectAll(request) with
            {
                Diagnostics = request.Identity.Alias == "i" ? [OptimizationDiagnostic.Info("Inner scan info.")] : [],
            }
        );

        var result = InstanceCreator.CompileWithDiagnostics(
            CorrelatedPlanningDiagnosticQuery,
            nameof(CompileWithDiagnostics_WhenCorrelatedSourceReportsOnlyInfo_RemainsQuiet),
            provider,
            _loggerResolver
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Warnings);
    }

    [TestMethod]
    public void CompileForInspection_WhenFinalOrderTakeCrossesJoin_ShouldKeepSourceRequestsEmpty()
    {
        var provider = new PlanningSchemaProvider(static request => SourcePlanResult.AcceptAll(request));
        var result = Inspect(
            "select l.Name from #planning.items() l inner join #planning.items() r on l.Name = r.Name order by l.Name take 1",
            provider
        );

        Assert.AreEqual(2, provider.Requests.Length);
        Assert.IsTrue(provider.Requests.All(static request => request.OrderBy.Count == 0));
        Assert.IsTrue(provider.Requests.All(static request => !request.Skip.HasValue));
        Assert.IsTrue(provider.Requests.All(static request => !request.Take.HasValue));
        Assert.Contains("SourcePlanning [SourcePlan]", result.PlanningText);
        Assert.DoesNotContain("source plan accepted: orderBy=1", result.PlanningText);
        Assert.DoesNotContain("source plan accepted: orderBy=0, skip=null, take=1", result.PlanningText);
        Assert.Contains("PhysicalTopN", result.PhysicalPlanText);
    }

    [TestMethod]
    public void CompileForInspection_WhenSourceAcceptsTake_ShouldRemoveRuntimeTake()
    {
        var provider = new PlanningSchemaProvider(static request => SourcePlanResult.AcceptAll(request));
        var result = Inspect("select p.Name from #planning.items() p take 2", provider);

        Assert.Contains("source plan accepted: columns=[Name], orderBy=0, skip=null, take=2", result.PlanningText);
        Assert.DoesNotContain("PhysicalTake", result.PhysicalPlanText);
    }

    [TestMethod]
    public void CompileForExecution_WhenSourceAcceptsSkipTake_ShouldPassPlanAndUseSourceSlice()
    {
        var provider = new PlanningSchemaProvider(
            static request => SourcePlanResult.AcceptAll(request),
            CreatePlanningRows()
        );
        var compiled = CompileForExecution("select p.Name from #planning.items() p skip 1 take 2", provider);

        var table = compiled.RunTable();
        Assert.AreEqual(2, table.Count);
        var executionPlans = provider.ExecutionPlans.ToArray();
        Assert.AreEqual(1, executionPlans.Length);
        var plan = executionPlans[0];

        Assert.AreEqual("bravo", table[0].ReadValue(0));
        Assert.AreEqual("alpha", table[1].ReadValue(0));
        Assert.AreEqual(1, plan.AcceptedSkip);
        Assert.AreEqual(2, plan.AcceptedTake);
    }

    [TestMethod]
    public void CompileForExecution_WhenSourceAcceptsFullOrderSkipTake_ShouldUseSourcePlanOnly()
    {
        var provider = new PlanningSchemaProvider(
            static request => SourcePlanResult.AcceptAll(request),
            CreatePlanningRows()
        );
        var inspection = Inspect("select p.Name from #planning.items() p order by p.Name skip 1 take 2", provider);
        var compiled = CompileForExecution(
            "select p.Name from #planning.items() p order by p.Name skip 1 take 2",
            provider
        );

        var table = compiled.RunTable();
        Assert.AreEqual(2, table.Count);
        var executionPlans = provider.ExecutionPlans.ToArray();
        Assert.AreEqual(1, executionPlans.Length);
        var plan = executionPlans[0];

        Assert.DoesNotContain("PhysicalTopOffset", inspection.PhysicalPlanText);
        Assert.AreEqual("bravo", table[0].ReadValue(0));
        Assert.AreEqual("charlie", table[1].ReadValue(0));
        Assert.AreEqual(1, plan.AcceptedOrderBy.Count);
        Assert.AreEqual(1, plan.AcceptedSkip);
        Assert.AreEqual(2, plan.AcceptedTake);
    }

    [TestMethod]
    public void CompileForExecution_WhenSourceRejectsOrdering_ShouldKeepResidualSort()
    {
        var provider = new PlanningSchemaProvider(
            static request => SourcePlanResult.RejectAll(request),
            CreatePlanningRows()
        );
        var inspection = Inspect("select p.Name from #planning.items() p order by p.Name take 2", provider);
        var compiled = CompileForExecution("select p.Name from #planning.items() p order by p.Name take 2", provider);

        var table = compiled.RunTable();

        Assert.Contains("PhysicalTopN", inspection.PhysicalPlanText);
        Assert.Contains("source plan residual: orderBy=1, skip=null, take=2", inspection.PlanningText);
        Assert.IsFalse(
            inspection.Warnings.Any(static warning => warning.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("alpha", table[0].ReadValue(0));
        Assert.AreEqual("bravo", table[1].ReadValue(0));
    }

    [TestMethod]
    public void CompileForInspection_WhenSourceRejectsPredicate_ShouldKeepRuntimeFilterAndWarn()
    {
        var provider = new PlanningSchemaProvider(static request => SourcePlanResult.RejectAll(request));
        var inspection = Inspect("select p.Name from #planning.items() p where p.Value > 1", provider);

        Assert.Contains("PhysicalFilter", inspection.PhysicalPlanText);
        Assert.Contains(
            "source plan residual: orderBy=0, skip=null, take=null, predicate=yes",
            inspection.PlanningText
        );
        Assert.IsFalse(
            inspection.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenSourceHasNoRequestedFallbackWork_ShouldNotWarn()
    {
        var provider = new PlanningSchemaProvider(static request => SourcePlanResult.RejectAll(request));
        var inspection = Inspect("select p.Name from #planning.items() p", provider);

        Assert.IsFalse(
            inspection.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenMovedPredicateCannotBeSourcePredicateDto_ShouldKeepRuntimeFilterWithoutFallbackWarning()
    {
        var inspection = Inspect(
            "select d.Dummy from #system.dual() d inner join #system.dual() e on d.Dummy = e.Dummy and ToUpper(d.Dummy) = 'SINGLE'"
        );

        Assert.Contains("SourcePredicateMovementExpansion", inspection.PlanningText);
        Assert.Contains("cannot be represented by the source predicate DTO", inspection.PlanningText);
        Assert.Contains("PhysicalFilter [(ToUpper(d.Dummy) = 'SINGLE')]", inspection.PhysicalPlanText);
        Assert.IsFalse(
            inspection.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning)
        );
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenCachedCompilationIsReused_ShouldKeepNoSourceFallbackWarning()
    {
        var query =
            $"select d.Dummy, '{Guid.NewGuid():N}' as CacheColdMarker from #system.dual() d "
            + "order by d.Dummy take 1";
        var assemblyName = Guid.NewGuid().ToString();
        var provider = new SystemSchemaProvider();

        var first = InstanceCreator.CompileWithDiagnostics(query, assemblyName, provider, _loggerResolver);
        var second = InstanceCreator.CompileWithDiagnostics(query, assemblyName, provider, _loggerResolver);

        Assert.IsTrue(first.Succeeded);
        Assert.IsTrue(second.Succeeded);
        Assert.IsFalse(first.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));
        Assert.IsFalse(second.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));

        using var firstQuery = first.CompiledQuery;
        using var secondQuery = second.CompiledQuery;
        var firstItems = GetBuildItems(first);
        var secondItems = GetBuildItems(second);
        Assert.IsTrue(firstItems.ContainsKey("COMPILATION"));
        Assert.IsTrue(secondItems.ContainsKey("PLANNING_RESULT"));
        Assert.IsTrue(
            secondItems.TryGetValue("STOP_AFTER_PLANNING", out var stopAfterPlanning) && stopAfterPlanning is true
        );
        Assert.IsFalse(secondItems.ContainsKey("COMPILATION"));
    }

    [TestMethod]
    public void CompileForInspection_WhenDescribeSourceReportsOptimizationDiagnostics_ShouldReportAndWarn()
    {
        var provider = new PlanningSchemaProvider(
            static request => SourcePlanResult.RejectAll(request),
            descriptorDiagnostics:
            [
                OptimizationDiagnostic.Info("descriptor found exact shape"),
                OptimizationDiagnostic.Warning("descriptor declined source-local optimization"),
            ]
        );
        var inspection = Inspect("select p.Name from #planning.items() p", provider);
        var result = InstanceCreator.CompileWithDiagnostics(
            "select p.Name from #planning.items() p",
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );

        Assert.Contains(
            "source plan diagnostic [DescribeSource]: Info - descriptor found exact shape",
            inspection.PlanningText
        );
        Assert.Contains(
            "source plan diagnostic [DescribeSource]: Warning - descriptor declined source-local optimization",
            inspection.PlanningText
        );
        Assert.IsTrue(inspection.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));
        Assert.IsTrue(result.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));
    }

    [TestMethod]
    public void CompileWithDiagnostics_WhenDescribeSourceReportsOnlyOptimizationInfo_ShouldNotWarn()
    {
        var provider = new PlanningSchemaProvider(
            static request => SourcePlanResult.RejectAll(request),
            descriptorDiagnostics: [OptimizationDiagnostic.Info("descriptor found exact shape")]
        );
        var result = InstanceCreator.CompileWithDiagnostics(
            "select p.Name from #planning.items() p",
            Guid.NewGuid().ToString(),
            provider,
            _loggerResolver
        );

        Assert.IsTrue(result.Succeeded);
        Assert.IsFalse(result.Warnings.Any(static item => item.Code == DiagnosticCode.MQ5013_SourceContractWarning));
    }

    [TestMethod]
    public void CompileForExecution_WhenSourceAcceptsOnlyOrdering_ShouldLowerResidualTake()
    {
        var provider = new PlanningSchemaProvider(AcceptOnlyOrdering, CreatePlanningRows());
        var inspection = Inspect("select p.Name from #planning.items() p order by p.Name take 2", provider);
        var compiled = CompileForExecution("select p.Name from #planning.items() p order by p.Name take 2", provider);

        var table = compiled.RunTable();
        Assert.AreEqual(2, table.Count);
        var executionPlan = provider.ExecutionPlans.Single();

        Assert.DoesNotContain("PhysicalTopN", inspection.PhysicalPlanText);
        Assert.Contains("PhysicalTake", inspection.PhysicalPlanText);
        Assert.Contains("source plan accepted: columns=[], orderBy=1, skip=null, take=null", inspection.PlanningText);
        Assert.Contains("source plan residual: orderBy=0, skip=null, take=2", inspection.PlanningText);
        Assert.AreEqual(1, executionPlan.AcceptedOrderBy.Count);
        Assert.IsFalse(executionPlan.AcceptedTake.HasValue);
        Assert.AreEqual("alpha", table[0].ReadValue(0));
        Assert.AreEqual("bravo", table[1].ReadValue(0));
    }

    private static SourcePlanResult AcceptOnlyOrdering(SourcePlanRequest request)
    {
        return new SourcePlanResult
        {
            ExecutionPlan = new SourceExecutionPlan { Identity = request.Identity, AcceptedOrderBy = request.OrderBy },
            AcceptedOrderBy = request.OrderBy,
            ResidualSkip = request.Skip,
            ResidualTake = request.Take,
        };
    }

    private static IReadOnlyList<PlanningEntity> CreatePlanningRows()
    {
        return
        [
            new PlanningEntity { Name = "delta", Value = 4 },
            new PlanningEntity { Name = "bravo", Value = 2 },
            new PlanningEntity { Name = "alpha", Value = 1 },
            new PlanningEntity { Name = "charlie", Value = 3 },
        ];
    }

    private static IReadOnlyDictionary<string, object> GetBuildItems(BuildResult result)
    {
        return result.BuildItems ?? throw new AssertFailedException("The compilation did not retain build artifacts.");
    }

    private sealed class PlanningSchemaProvider(
        Func<SourcePlanRequest, SourcePlanResult> planner,
        IReadOnlyList<PlanningEntity>? rows = null,
        IReadOnlyList<OptimizationDiagnostic>? descriptorDiagnostics = null
    ) : ISchemaProvider
    {
        private readonly ConcurrentBag<SourcePlanRequest> _requests = [];
        private readonly ConcurrentBag<SourceExecutionPlan> _executionPlans = [];
        private readonly IReadOnlyList<OptimizationDiagnostic> _descriptorDiagnostics = descriptorDiagnostics ?? [];
        private readonly IReadOnlyList<PlanningEntity> _rows =
            rows ?? [new PlanningEntity { Name = "left", Value = 1 }, new PlanningEntity { Name = "right", Value = 2 }];

        public int DescribeCount { get; private set; }

        public SourcePlanRequest[] Requests => _requests.ToArray();

        public IReadOnlyCollection<SourceExecutionPlan> ExecutionPlans => _executionPlans.ToArray();

        public ISchema GetSchema(string schema)
        {
            if (!PlanningSchema.MatchesName(schema))
                throw new NotSupportedException(schema);

            return new PlanningSchema(
                planner,
                _requests,
                _executionPlans,
                _rows,
                _descriptorDiagnostics,
                () => DescribeCount++
            );
        }
    }

    private sealed class PlanningSchema(
        Func<SourcePlanRequest, SourcePlanResult> planner,
        ConcurrentBag<SourcePlanRequest> requests,
        ConcurrentBag<SourceExecutionPlan> executionPlans,
        IReadOnlyList<PlanningEntity> rows,
        IReadOnlyList<OptimizationDiagnostic> descriptorDiagnostics,
        Action onDescribe
    ) : SchemaBase(SchemaName, CreateLibrary())
    {
        public const string SchemaName = "planning";

        private const string Items = "items";

        public static bool MatchesName(string schema)
        {
            return string.Equals(schema, SchemaName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(schema, $"#{SchemaName}", StringComparison.OrdinalIgnoreCase);
        }

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext metadataContext,
            params object?[] parameters
        )
        {
            if (string.Equals(name, Items, StringComparison.OrdinalIgnoreCase))
                return new PlanningTable();

            throw new NotSupportedException(name);
        }

        public override SourceDescriptor DescribeSource(
            string name,
            SourceDescribeContext context,
            params object?[] parameters
        )
        {
            onDescribe();
            var descriptor = base.DescribeSource(name, context, parameters);
            return descriptorDiagnostics.Count == 0
                ? descriptor
                : descriptor with
                {
                    Diagnostics = descriptor.Diagnostics.Concat(descriptorDiagnostics).ToArray(),
                };
        }

        public override SourcePlanResult TryPlanSource(
            string name,
            SourcePlanRequest request,
            params object?[] parameters
        )
        {
            requests.Add(request);
            return planner(request);
        }

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext executionContext,
            TArguments nativeArguments
        )
        {
            if (string.Equals(name, Items, StringComparison.OrdinalIgnoreCase))
            {
                executionPlans.Add(executionContext.Plan);
                return EnsureSourceType<T, PlanningEntity>(
                    name,
                    new PlanningRowSource(ApplyPlan(rows, executionContext.Plan))
                );
            }

            throw new NotSupportedException(name);
        }

        private static PlanningEntity[] ApplyPlan(IReadOnlyList<PlanningEntity> sourceRows, SourceExecutionPlan plan)
        {
            IEnumerable<PlanningEntity> query = sourceRows;
            IOrderedEnumerable<PlanningEntity>? ordered = null;

            foreach (var order in plan.AcceptedOrderBy)
            {
                var keySelector = CreateKeySelector(order.Column.Name);
                ordered =
                    ordered == null
                        ? ApplyFirstOrdering(query, keySelector, order.Direction)
                        : ApplyNextOrdering(ordered, keySelector, order.Direction);
            }

            if (ordered != null)
                query = ordered;

            if (plan.AcceptedSkip.HasValue)
                query = query.Skip((int)plan.AcceptedSkip.Value);

            if (plan.AcceptedTake.HasValue)
                query = query.Take((int)plan.AcceptedTake.Value);

            return query.ToArray();
        }

        private static Func<PlanningEntity, object> CreateKeySelector(string columnName)
        {
            return columnName switch
            {
                nameof(PlanningEntity.Name) => static entity => entity.Name,
                nameof(PlanningEntity.Value) => static entity => entity.Value,
                _ => static entity => entity.Name,
            };
        }

        private static IOrderedEnumerable<PlanningEntity> ApplyFirstOrdering(
            IEnumerable<PlanningEntity> rows,
            Func<PlanningEntity, object> keySelector,
            OrderDirection direction
        )
        {
            return direction == OrderDirection.Descending
                ? rows.OrderByDescending(keySelector)
                : rows.OrderBy(keySelector);
        }

        private static IOrderedEnumerable<PlanningEntity> ApplyNextOrdering(
            IOrderedEnumerable<PlanningEntity> rows,
            Func<PlanningEntity, object> keySelector,
            OrderDirection direction
        )
        {
            return direction == OrderDirection.Descending
                ? rows.ThenByDescending(keySelector)
                : rows.ThenBy(keySelector);
        }

        private static MethodsAggregator CreateLibrary()
        {
            var methodsManager = new MethodsManager();
            methodsManager.RegisterLibraries(new EmptyLibrary());
            return new MethodsAggregator(methodsManager);
        }
    }

    private sealed class PlanningTable : ISchemaTable
    {
        public ISchemaColumn[] Columns { get; } =
        [
            new SchemaColumn(nameof(PlanningEntity.Name), 0, typeof(string)),
            new SchemaColumn(nameof(PlanningEntity.Value), 1, typeof(int)),
        ];

        public ISchemaColumn? GetColumnByName(string name)
        {
            return Columns.SingleOrDefault(column => column.ColumnName == name);
        }

        public ISchemaColumn[] GetColumnsByName(string name)
        {
            return Columns.Where(column => column.ColumnName == name).ToArray();
        }

        public SchemaTableMetadata Metadata { get; } = new(typeof(PlanningEntity));
    }

    private sealed class PlanningRowSource(IReadOnlyList<PlanningEntity> rows) : RowSourceBase<PlanningEntity>
    {
        protected override void CollectChunks(IChunkWriter<PlanningEntity> writer)
        {
            writer.Write(rows);
        }
    }

    public sealed class PlanningEntity
    {
        public string Name { get; init; } = string.Empty;

        public int Value { get; init; }
    }
}
