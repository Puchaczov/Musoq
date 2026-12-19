using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.Wildcard;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

public sealed partial class ProjectionSensitiveWildcardTests
{
    private const int DeterministicThreshold = -1_000_000;

    private const string PipelineQuery =
        "select * exclude (Other) replace (Score + 1 as Score) from #wildcard.rows() a "
        + "where a.Other = 'source-column' order by a.Score desc";

    [TestMethod]
    public void LegacyObjectRows_ShouldBeRejectedBeforeOpeningTheSource()
    {
        var recorder = new ProjectionSensitiveWildcardRecorder();
        var exception = Assert.Throws<Musoq.Converter.Exceptions.MusoqQueryException>(() =>
            InstanceCreator.CompileForExecution(
                PipelineQuery,
                Guid.NewGuid().ToString(),
                new ProjectionSensitiveWildcardSchemaProvider(recorder, queryScopedRowsEnabled: false),
                new TestsLoggerResolver()
            )
        );
        Assert.AreEqual(DiagnosticCode.MQ3071_SourceContractError, exception.PrimaryEnvelope.Code);
        Assert.Contains("native query-scoped transfer", exception.Message);
        Assert.IsEmpty(recorder.ExecutionContexts);
        Assert.IsEmpty(recorder.QueryScopedExecutionContexts);
    }

    [TestMethod]
    public void QueryScopedExecution_ShouldRetainPredicateAndReplacementInputs()
    {
        var recorder = new ProjectionSensitiveWildcardRecorder();
        using var query = InstanceCreator.CompileForExecution(
            PipelineQuery,
            Guid.NewGuid().ToString(),
            new ProjectionSensitiveWildcardSchemaProvider(recorder, queryScopedRowsEnabled: true),
            new TestsLoggerResolver()
        );

        using var table = query.RunTable();

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Id", typeof(int)),
            ("Name", typeof(string)),
            ("Score", typeof(int))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, [1, "Ada", 11]);
        Assert.IsTrue(recorder.MetadataRequests.Any(static request => request.Length == 0));
        Assert.IsEmpty(recorder.ExecutionContexts);
        Assert.IsNotEmpty(recorder.QueryScopedExecutionContexts);
        Assert.IsNotEmpty(recorder.QueryScopedShapes);
        Assert.IsTrue(
            recorder
                .QueryScopedShapes.SelectMany(static shape => shape)
                .Any(static field => string.Equals(field.Name, "Other", StringComparison.OrdinalIgnoreCase)),
            "Query-scoped transfer must carry the excluded predicate column."
        );
    }

    [TestMethod]
    public void Inspection_ShouldDiscoverCompleteSchemaAndRenderFinalProjection()
    {
        var recorder = new ProjectionSensitiveWildcardRecorder();
        var inspection = InstanceCreator.CompileForInspection(
            PipelineQuery,
            Guid.NewGuid().ToString(),
            new ProjectionSensitiveWildcardSchemaProvider(recorder),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(string.IsNullOrWhiteSpace(inspection.GeneratedCSharpCode));
        Assert.IsTrue(inspection.Diagnostics.All(static diagnostic => !diagnostic.IsError));
        Assert.Contains("Score", inspection.GeneratedCSharpCode);
        Assert.IsTrue(recorder.MetadataRequests.Any(static request => request.Length == 0));
    }

    [TestMethod]
    public void DiagnosticCompilation_ShouldCollectValidAndInvalidWildcardResults()
    {
        var validRecorder = new ProjectionSensitiveWildcardRecorder();
        var valid = InstanceCreator.CompileWithDiagnostics(
            PipelineQuery,
            Guid.NewGuid().ToString(),
            new ProjectionSensitiveWildcardSchemaProvider(validRecorder),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(valid.Succeeded, string.Join(Environment.NewLine, valid.Errors));
        Assert.IsTrue(valid.Diagnostics.All(static diagnostic => !diagnostic.IsError));
        Assert.IsTrue(validRecorder.MetadataRequests.Any(static request => request.Length == 0));

        var invalid = InstanceCreator.CompileWithDiagnostics(
            "select * exclude (Missing) from #wildcard.rows() a",
            Guid.NewGuid().ToString(),
            new ProjectionSensitiveWildcardSchemaProvider(new ProjectionSensitiveWildcardRecorder()),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(invalid.Succeeded);
        Assert.IsTrue(
            invalid.Errors.Any(static diagnostic => diagnostic.Code == DiagnosticCode.MQ3041_StarExcludeColumnNotFound)
        );
    }

    [TestMethod]
    public void RepeatedCompilation_ShouldReuseSemanticExecutionArtifactWithoutChangingResults()
    {
        var queryText = $"select * exclude (Other) from #wildcard.rows() a where a.Id > {DeterministicThreshold}";
        var recorder = new ProjectionSensitiveWildcardRecorder();
        var provider = new ProjectionSensitiveWildcardSchemaProvider(recorder);

        var first = InstanceCreator.CompileWithDiagnostics(
            queryText,
            $"ProjectionSensitiveWildcardCacheFirst_{Guid.NewGuid():N}",
            provider,
            new TestsLoggerResolver()
        );
        Assert.IsTrue(first.Succeeded, string.Join(Environment.NewLine, first.Errors));
        Assert.IsNotNull(first.BuildItems);
        Assert.IsFalse(first.BuildItems.StopAfterPlanning);
        using (var firstTable = first.CompiledQuery!.RunTable())
            TableMaterializationTestHelper.AssertRowsInOrder(firstTable, [1, "Ada", 10]);
        first.CompiledQuery.Dispose();

        var second = InstanceCreator.CompileWithDiagnostics(
            queryText,
            $"ProjectionSensitiveWildcardCacheSecond_{Guid.NewGuid():N}",
            provider,
            new TestsLoggerResolver()
        );
        Assert.IsTrue(second.Succeeded, string.Join(Environment.NewLine, second.Errors));
        Assert.IsNotNull(second.BuildItems);
        Assert.IsTrue(second.BuildItems.StopAfterPlanning);
        using (var secondTable = second.CompiledQuery!.RunTable())
            TableMaterializationTestHelper.AssertRowsInOrder(secondTable, [1, "Ada", 10]);
        second.CompiledQuery.Dispose();
    }

    [TestMethod]
    public void StaticSchemaStar_ShouldRetainExistingExpansionBehavior()
    {
        using var table = InstanceCreator
            .CompileForExecution(
                "select * from #A.entities() a where a.Population > 0",
                Guid.NewGuid().ToString(),
                new BasicSchemaProvider<BasicEntity>(
                    new Dictionary<string, IEnumerable<BasicEntity>>
                    {
                        ["#A"] = [new BasicEntity("Ada", 50m) { Population = 10m }],
                    }
                ),
                new TestsLoggerResolver()
            )
            .RunTable();

        Assert.AreEqual(9, table.Columns.Count());
        Assert.AreEqual(1, table.Count);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Name", typeof(string)),
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("Population", typeof(decimal)),
            ("Money", typeof(decimal)),
            ("Month", typeof(string)),
            ("Time", typeof(System.DateTime)),
            ("Id", typeof(int)),
            ("NullableValue", typeof(int?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["", "", null, 10m, 50m, "Ada", default(System.DateTime), 0, null]
        );
    }
}
