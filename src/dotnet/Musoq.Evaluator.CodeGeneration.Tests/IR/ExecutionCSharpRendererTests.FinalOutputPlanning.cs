using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.CodeGeneration;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.Tests.IR;

public sealed partial class ExecutionCSharpRendererTests
{
    [TestMethod]
    public void ResultStream_BindsOnlyFinalWritesAndElidesTheTerminalCollection()
    {
        var plan = CreatePlan();
        var stream = plan.ResultStream;
        Assert.IsNotNull(stream);
        Assert.IsFalse(stream.RequiresBuffer);
        Assert.AreSame(plan.FinalResult!.ColumnMetadata, stream.CompleteResult.Columns);
        Assert.IsTrue(stream.EmitRow.Accepts(plan.FinalResult.TableName));
        Assert.IsFalse(stream.EmitRow.Accepts("innerBuffer"));
        Assert.IsFalse(
            stream.Body.Nodes.Any(node =>
                node is ExecutionCreateTable or ExecutionEnsureTableCapacity or ExecutionReturnTable
            )
        );
        Assert.AreSame(stream, plan.ResultStream);
        Assert.AreNotSame(stream, (plan with { Body = new ExecutionBlock(plan.Body.Nodes) }).ResultStream);
    }

    [TestMethod]
    public void FinalOutputPlanning_FreshExclusiveSortBuffer_TransfersOwnership()
    {
        var plan = CreateOwnedSortPlan();

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var render));
        Assert.AreEqual("result", plan.ResultStream!.CompleteResult.OwnedBuffer);
        Assert.IsTrue(plan.ResultStream.Body.Nodes.Any(node => node is ExecutionCreateTable { Table.Name: "result" }));
        var owned = render.FinalSinkPlans.TypedOutput.OwnedBuffer;
        Assert.IsNotNull(owned);
        Assert.AreEqual("result", owned.SourceName);
        Assert.AreEqual("__musoqSequence", owned.SequenceField);
        Assert.AreEqual(FinalOutputRowRepresentation.SelectShape, render.FinalSinkPlans.TypedOutput.RowRepresentation);
        Assert.AreEqual(
            FinalOutputRowRepresentation.OwnedBufferRow,
            render.FinalSinkPlans.StreamOutput.RowRepresentation
        );
        Assert.IsFalse(render.FinalSinkPlans.StreamOutput.RequiresRowConversion);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void FinalOutputPlanning_BufferHasAnotherConsumer_KeepsCopyingPath(bool afterSort)
    {
        var plan = CreateOwnedSortPlan();
        var nodes = plan.Body.Nodes.ToList();
        var source = new ExecutionVariable(afterSort ? "resultSorted" : "result", typeof(object));
        var position = afterSort ? nodes.Count - 1 : nodes.Count - 2;
        nodes.Insert(position, new ExecutionStoreTable(source, 0));
        plan = plan with { Body = new ExecutionBlock(nodes) };

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var render));
        Assert.IsNull(render.FinalSinkPlans.TypedOutput.OwnedBuffer);
        Assert.IsNull(render.FinalSinkPlans.StreamOutput.OwnedBuffer);
    }

    private static ExecutionPlan CreateOwnedSortPlan()
    {
        var plan = CreatePlan();
        var result = plan.FinalResult!;
        var target = new ExecutionVariable("resultSorted", typeof(object));
        var body = new ExecutionBlock([
            .. plan.Body.Nodes.SkipLast(1),
            new ExecutionSortTable(result.Source, target, [new ExecutionOrderField("Name", 0, typeof(string), false)]),
            new ExecutionReturnTable(target),
        ]);
        return plan with { Body = body, FinalResult = result with { TableName = target.Name, Source = target } };
    }

    [TestMethod]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void FinalOutputPlanning_ExclusiveRecordBuffer_ShouldReuseOnlyReferenceCarriers(bool valueType, bool reuse)
    {
        var plan = CreateOwnedRecordPlan(valueType);
        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var render));
        Assert.AreEqual(reuse, render.FinalSinkPlans.StreamOutput.ReturnsOwnedRows);
        Assert.IsFalse(render.FinalSinkPlans.TypedOutput.ReturnsOwnedRows);
    }

    [TestMethod]
    public void FinalOutputPlanning_RecordCarrier_ShouldKeepHiddenKeyOutsideTheResultContract()
    {
        var plan = CreateOwnedRecordPlan(false);
        var final = plan.FinalResult!;
        var renderer = new ExecutionCSharpRenderer();
        var carrier = renderer
            .RenderClassMembers(plan, final.TableName, "ResultShape0", final.Shape.Fields)
            .OfType<ClassDeclarationSyntax>()
            .Single(type => type.Identifier.ValueText == "OrderedRecord");
        var methods = carrier.Members.OfType<MethodDeclarationSyntax>().ToArray();

        Assert.AreEqual("Row", carrier.BaseList!.Types.Single().Type.ToString());
        Assert.AreEqual(
            "1",
            carrier
                .Members.OfType<PropertyDeclarationSyntax>()
                .Single(property => property.Identifier.ValueText == "Count")
                .ExpressionBody!.Expression.ToString()
        );
        Assert.IsTrue(
            carrier
                .Members.OfType<PropertyDeclarationSyntax>()
                .Any(property => property.Identifier.ValueText == "HiddenKey")
        );
        Assert.DoesNotContain(
            "HiddenKey",
            methods.Single(method => method.Identifier.ValueText == "VisitColumns").ToString()
        );
        Assert.IsFalse(methods.Any(method => method.Identifier.ValueText is "HasColumn" or "AssignValue"));
        Assert.DoesNotContain(
            "HiddenKey",
            methods.Single(method => method.Identifier.ValueText == "GetValue").ToString()
        );
    }

    private static ExecutionPlan CreateOwnedRecordPlan(bool valueType)
    {
        var plan = CreatePlan();
        var result = plan.FinalResult!;
        var list = new ExecutionVariable("orderedRecords", typeof(object));
        var hidden = new FieldBinding(
            "HiddenKey",
            "HiddenKey",
            1,
            typeof(int),
            FieldNullability.Unknown,
            new GeneratedFieldAccess("HiddenKey")
        );
        var record = new GeneratedRecordShape("OrderedRecord", [.. result.Shape.Fields, hidden], valueType);
        return plan with
        {
            Shapes = [.. plan.Shapes, record],
            Body = new ExecutionBlock([
                new ExecutionCreateRecordList(list, record),
                new ExecutionAppendRecord(
                    list,
                    record,
                    [
                        new ExecutionRowValue("Name", new ExecutionLiteral("visible", typeof(string))),
                        new ExecutionRowValue("HiddenKey", new ExecutionLiteral(7, typeof(int))),
                    ]
                ),
                new ExecutionOrderRecordList(
                    list,
                    record,
                    [new ExecutionOrderField("HiddenKey", 1, typeof(int), false)],
                    new ExecutionFullOrderRecordSelection()
                ),
                new ExecutionCreateTable(result.Source, result.Shape),
                new ExecutionMaterializeRecordListToTable(list, result.Source, record, result.Shape, [0], []),
                new ExecutionReturnTable(result.Source),
            ]),
        };
    }

    [TestMethod]
    public void FinalOutputPlanning_ReusesOneResultForTheSameImmutablePlan()
    {
        var plan = CreatePlan();

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var first));
        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var second));

        Assert.AreSame(first, second);
        Assert.IsTrue(first.FinalSinkPlans.StreamOutput.IsSupported);
        Assert.IsFalse(first.FinalSinkPlans.StreamOutput.BufferFinalRows);
        Assert.IsFalse(first.FinalSinkPlans.StreamOutput.ReuseStoredRows);
    }

    [TestMethod]
    public void FinalOutputPlanning_RecordCopyWithDifferentBodyHasIndependentDecisions()
    {
        var original = CreatePlan();
        var copy = original with { Body = new ExecutionBlock([]) };

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(original, out var first));
        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(copy, out var second));

        Assert.AreNotSame(first, second);
        Assert.IsTrue(first.FinalSinkPlans.StreamOutput.IsSupported);
        Assert.IsFalse(second.FinalSinkPlans.StreamOutput.IsSupported);
    }

    [TestMethod]
    public void FinalOutputPlanning_PostOperationsShareImmutableSourceBufferMappings()
    {
        var plan = CreateProjectionPostOperationPlan();
        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var renderPlan));
        var output = renderPlan.FinalSinkPlans.StreamOutput;

        CollectionAssert.AreEquivalent(
            new[] { "result", "resultDistinct", "resultSorted", "resultSkipped" },
            new List<string>(output.SourceBuffers.Keys)
        );
        Assert.IsFalse(output.BufferFinalRows);
        Assert.IsFalse(plan.ResultStream!.RequiresBuffer);
        Assert.IsFalse(output.ReuseStoredRows);
        Assert.AreEqual(FinalOutputRowRepresentation.SelectShape, output.RowRepresentation);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, string>)output.SourceBuffers).Add("unexpected", "ResultShape0")
        );
    }

    [TestMethod]
    public void FinalOutputPlanning_SerialTableRowsKeepTypedAdaptationAndOwnershipIndependent()
    {
        var plan = CreatePlan();
        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var renderPlan));

        Assert.AreEqual(
            FinalOutputRowRepresentation.GeneratedRow,
            renderPlan.FinalSinkPlans.StreamOutput.RowRepresentation
        );
        Assert.AreEqual(
            FinalOutputRowRepresentation.SelectShape,
            renderPlan.FinalSinkPlans.TypedOutput.RowRepresentation
        );
        Assert.IsFalse(renderPlan.FinalSinkPlans.StreamOutput.RequiresRowConversion);
        Assert.IsFalse(renderPlan.FinalSinkPlans.StreamOutput.ReuseStoredRows);
        Assert.IsFalse(renderPlan.FinalSinkPlans.StreamOutput.BufferFinalRows);
    }

    [TestMethod]
    public void FinalOutputPlanning_MismatchedRowLayoutKeepsShapeAdaptation()
    {
        var plan = CreatePlan();
        plan = plan with
        {
            FinalResult = plan.FinalResult! with
            {
                Shape = new GeneratedRowShape("OtherRow", plan.FinalResult.Shape.Fields),
            },
        };

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var renderPlan));

        Assert.AreEqual(
            FinalOutputRowRepresentation.SelectShape,
            renderPlan.FinalSinkPlans.StreamOutput.RowRepresentation
        );
    }

    [TestMethod]
    public void FinalOutputPlanning_ExistingRowAppendKeepsShapeAdaptation()
    {
        var plan = CreatePlan();
        var result = plan.FinalResult!;
        var sharedRow = new ExecutionVariable("sharedRow", typeof(object));
        plan = plan with
        {
            Body = new ExecutionBlock([
                new ExecutionCreateTable(result.Source, result.Shape),
                new ExecutionCreateGeneratedRow(
                    sharedRow,
                    result.Shape,
                    [new ExecutionRowValue("Name", new ExecutionLiteral("shared", typeof(string)))],
                    []
                ),
                new ExecutionAppendExistingRow(result.Source, sharedRow),
                new ExecutionAppendExistingRow(result.Source, sharedRow),
                new ExecutionReturnTable(result.Source),
            ]),
        };

        Assert.IsTrue(StreamResultInfoResolver.TryResolveRenderPlan(plan, out var renderPlan));

        Assert.AreEqual(
            FinalOutputRowRepresentation.SelectShape,
            renderPlan.FinalSinkPlans.StreamOutput.RowRepresentation
        );
        Assert.IsFalse(renderPlan.FinalSinkPlans.StreamOutput.ReuseStoredRows);
    }
}
