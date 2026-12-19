using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.CodeGeneration;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests.IR;

public sealed partial class ExecutionCSharpRendererTests
{
    [TestMethod]
    public void ContextualProjectionExposesGeneratedRowsAndSchemaDirectly()
    {
        using var workspace = new AdhocWorkspace();
        var context = new RenderContext(
            SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp),
            new RenderContextOptions(AssemblyName: "Query.Compiled_Test", ResultMode: QueryResultMode.Rows)
        );
        var renderer = new CSharpRenderer(context);
        var outcome = renderer.TryRenderExecutionQueryMethod(CreatePlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        context.AddClassMember(outcome.Method!.Value.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        Assert.Contains("IRowRunnable", code);
        Assert.Contains("new ResultColumns(__columns_", code);
        Assert.Contains("IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)", code);
        Assert.Contains("return ComputeRows_compiled_0(queryContext);", code);
        Assert.DoesNotContain("private Table ComputeTable_", code);
    }

    [TestMethod]
    public void WhenRenderingDefaultResult_ForSimpleProjection_ShouldEmitDirectRowsWithoutComputeTable()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(generator, new RenderContextOptions(AssemblyName: "Query.Compiled_Test"));
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreatePlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.RowEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        Assert.IsNull(method.Metadata.FinalSinkRejectionReason);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "using Musoq.Runtime;");
        StringAssert.Contains(code, "public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)");
        Assert.DoesNotContain("QueryRows.DeferredTable", code);
        StringAssert.Contains(code, "new ResultColumns(__columns_");
        StringAssert.Contains(code, "private IEnumerable<ResultRow0> ComputeRows_compiled_0(");
        Assert.DoesNotContain("new QueryEnumerable<", code);
        Assert.DoesNotContain("TableProjectionRows.", code);
        StringAssert.Contains(code, "yield return new ResultRow0(p.Name);");
        Assert.IsFalse(code.Contains("new ResultColumns(new Column[]", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("private sealed class ResultShape0 : Row", StringComparison.Ordinal));
        StringAssert.Contains(code, "finally");
        Assert.IsFalse(
            code.Contains("private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(", StringComparison.Ordinal)
        );
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
        Assert.IsFalse(
            code.Contains(
                "return ComputeTable_compiled_0(Provider, SourceRuntimeSettingsBySourceContextId, SourceExecutionPlans, Logger, token);",
                StringComparison.Ordinal
            ),
            "The public row stream must use ComputeRows_* directly."
        );
    }

    [TestMethod]
    public void WhenRenderingStream_ForSimpleProjection_ShouldEmitDirectRowsWithoutComputeTable()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(
            generator,
            new RenderContextOptions(
                AssemblyName: "Query.Compiled_Test",
                ResultMode: QueryResultMode.Rows,
                FinalResultSinkKind: FinalResultSinkKind.RowEnumerable
            )
        );
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreatePlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.RowEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "using Musoq.Runtime;");
        StringAssert.Contains(code, "public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)");
        Assert.DoesNotContain("QueryRows.DeferredTable", code);
        StringAssert.Contains(code, "new ResultColumns(__columns_");
        StringAssert.Contains(code, "private IEnumerable<ResultRow0> ComputeRows_compiled_0(");
        Assert.DoesNotContain("new QueryEnumerable<", code);
        Assert.DoesNotContain("TableProjectionRows.", code);
        StringAssert.Contains(code, "yield return new ResultRow0(p.Name);");
        Assert.IsFalse(code.Contains("new ResultColumns(new Column[]", StringComparison.Ordinal));
        Assert.IsFalse(
            code.Contains("private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(", StringComparison.Ordinal)
        );
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
        Assert.IsFalse(
            code.Contains(
                "return ComputeTable_compiled_0(Provider, SourceRuntimeSettingsBySourceContextId, SourceExecutionPlans, Logger, token);",
                StringComparison.Ordinal
            ),
            "The public row stream must use ComputeRows_* directly."
        );
    }

    [TestMethod]
    public void WhenRenderingDefaultResult_ForBlockingShape_ShouldEmitDirectShapeRows()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(generator, new RenderContextOptions(AssemblyName: "Query.Compiled_Test"));
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreatePostOperationMetadataPlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.RowEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        Assert.IsNull(method.Metadata.FinalSinkRejectionReason);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(");
        StringAssert.Contains(code, "private IEnumerable<ResultRow0> ComputeRows_compiled_0(");
        Assert.DoesNotContain("__musoqFinalShapeRows", code);
        StringAssert.Contains(code, "yield return ");
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingDefaultResult_ForParallelProjection_ShouldStreamBoundedRanges()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(generator, new RenderContextOptions(AssemblyName: "Query.Compiled_Test"));
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreateParallelProjectionPlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.GeneratedRowParallelStream, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.OrderedParallelRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "private IEnumerable<ResultRow0> ComputeRows_compiled_0(");
        StringAssert.Contains(code, "EvaluationHelper.ProjectChunkedRowsParallel<");
        Assert.DoesNotContain("EvaluationHelper.GetParallelProjectionRowsOrEmpty<", code);
        Assert.DoesNotContain("QueryRows.FromRowShards", code);
        Assert.IsFalse(code.Contains("TableProjectionRows.ProjectRowsSerial<", StringComparison.Ordinal));
        Assert.Contains("yield return __musoqProjectedRow;", code);
        Assert.DoesNotContain("new QueryEnumerable<", code);
        Assert.IsFalse(
            code.Contains("private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(", StringComparison.Ordinal)
        );
        Assert.IsFalse(code.Contains("TypedProjectionRows.ProjectValuesParallel<", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("yield return new ResultRow0(__musoqShapeRow.Name);", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingDefaultResult_ForParallelProjectionWithRowLocalCse_ShouldStreamOptionalRows()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(generator, new RenderContextOptions(AssemblyName: "Query.Compiled_Test"));
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(
            CreateParallelProjectionPlanWithRowLocalMethodCse(),
            "compiled"
        );
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.GeneratedRowParallelStream, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.OrderedParallelRows, method.Metadata.RowPathKind);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "EvaluationHelper.ProjectChunkedRowsParallel<");
        Assert.DoesNotContain("QueryRows.FromRowShards", code);
        Assert.IsFalse(code.Contains("TableProjectionRows.ProjectOptionalRowsSerial<", StringComparison.Ordinal));
        StringAssert.Contains(code, "string upper = (string)libraryBase0.ToUpper(p.Name);");
        StringAssert.Contains(code, "return new ResultRow0(p.Name, upper);");
        Assert.IsFalse(
            code.Contains("private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(", StringComparison.Ordinal)
        );
        Assert.IsFalse(code.Contains("TypedProjectionRows.ProjectOptionalValuesParallel<", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingTypedEnumerable_ForSimpleProjection_ShouldReportDirectRowsMetadata()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(
            generator,
            new RenderContextOptions(
                AssemblyName: "Query.Compiled_Test",
                ResultMode: QueryResultMode.TypedEnumerable,
                OutputType: typeof(TestNameDto),
                FinalResultSinkKind: FinalResultSinkKind.TypedSerialEnumerable
            )
        );
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreatePlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.TypedSerialEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(
            code,
            "private IEnumerable<Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto> ComputeRows_compiled_0("
        );
        Assert.DoesNotContain("TypedProjectionRows.ProjectValuesSerial<", code);
        StringAssert.Contains(
            code,
            "yield return new Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto"
        );
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingTypedEnumerable_ForParallelProjection_ShouldEmitTypedShardBackedRows()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(
            generator,
            new RenderContextOptions(
                AssemblyName: "Query.Compiled_Test",
                ResultMode: QueryResultMode.TypedEnumerable,
                OutputType: typeof(TestNameDto),
                FinalResultSinkKind: FinalResultSinkKind.TypedSerialEnumerable
            )
        );
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreateParallelProjectionPlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.TypedParallelStream, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.OrderedParallelRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(
            code,
            "private IEnumerable<Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto> ComputeRows_compiled_0("
        );
        StringAssert.Contains(code, "TypedProjectionRows.ProjectChunkedValuesParallel<");
        Assert.DoesNotContain("EvaluationHelper.GetParallelProjectionRowsOrEmpty<", code);
        Assert.DoesNotContain("QueryRows.FromShards", code);
        Assert.IsFalse(code.Contains("TypedProjectionRows.ProjectValuesSerial<", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingTypedEnumerable_ForProjectionPostOperations_ShouldEmitTypedPostOperationRows()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(
            generator,
            new RenderContextOptions(
                AssemblyName: "Query.Compiled_Test",
                ResultMode: QueryResultMode.TypedEnumerable,
                OutputType: typeof(TestNameDto),
                FinalResultSinkKind: FinalResultSinkKind.TypedSerialEnumerable
            )
        );
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreateProjectionPostOperationPlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.TypedSerialEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(
            code,
            "public IEnumerable<Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto> Run(CancellationToken token)"
        );
        StringAssert.Contains(code, "TableProjectionRows.ProjectRowsSerial<");
        StringAssert.Contains(code, "TypedPostOperationRows.Distinct<ResultRow0>");
        StringAssert.Contains(code, "TypedPostOperationRows.Order<ResultRow0>");
        StringAssert.Contains(code, "__musoqTypedPostRows = __musoqTypedPostRows.Skip(1);");
        StringAssert.Contains(code, "__musoqTypedPostRows = __musoqTypedPostRows.Take(2);");
        StringAssert.Contains(
            code,
            "TypedPostOperationRows.Project<ResultRow0, Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto>"
        );
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenRenderingTypedEnumerable_ForHiddenSortProjectionPostOperations_ShouldEmitTypedShapeRows()
    {
        using var workspace = new AdhocWorkspace();
        var generator = SyntaxGenerator.GetGenerator(workspace, LanguageNames.CSharp);
        var context = new RenderContext(
            generator,
            new RenderContextOptions(
                AssemblyName: "Query.Compiled_Test",
                ResultMode: QueryResultMode.TypedEnumerable,
                OutputType: typeof(TestNameDto),
                FinalResultSinkKind: FinalResultSinkKind.TypedSerialEnumerable
            )
        );
        var renderer = new CSharpRenderer(context);

        var outcome = renderer.TryRenderExecutionQueryMethod(CreateHiddenSortProjectionPostOperationPlan(), "compiled");
        Assert.IsTrue(outcome.IsSupported, outcome.UnsupportedReason);
        var method = outcome.Method!.Value;
        Assert.AreEqual(FinalResultSinkKind.TypedSerialEnumerable, method.Metadata.FinalResultSinkKind);
        Assert.AreEqual(QueryResultRowPathKind.DirectRows, method.Metadata.RowPathKind);
        Assert.IsFalse(method.Metadata.BuffersFinalRows);
        Assert.AreEqual(FinalProjectionSinkRejectionKind.None, method.Metadata.FinalSinkRejectionKind);
        context.AddClassMember(method.MethodDeclaration);
        var code = renderer.RenderCompilationUnit("compiled").NormalizeWhitespace().ToFullString();

        StringAssert.Contains(code, "private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(");
        StringAssert.Contains(
            code,
            "private IEnumerable<Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto> ComputeRows_compiled_0("
        );
        StringAssert.Contains(code, "foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(");
        StringAssert.Contains(
            code,
            "yield return new Musoq.Evaluator.Tests.IR.ExecutionCSharpRendererTests.TestNameDto((string)__musoqShapeRow.Name);"
        );
        Assert.IsFalse(code.Contains("private Table ComputeTable_compiled_0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("QueryRows.FromTable<ResultRow0>", StringComparison.Ordinal));
    }

    public sealed record TestNameDto(string Name);
}
