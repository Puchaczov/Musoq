using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class TextFieldDemandTests : BasicEntityTestBase
{
    private const string Definition = "text Parts { Header: until '|', Body: rest }; ";

    [TestMethod]
    public void LengthOnlyFields_CountUtf16UnitsAndPreserveEmptyFields()
    {
        AssertQueryRows(
            Definition
                + """
                select Length(p.Header) as H, Length(p.Body) as B
                from values { (S: 'a😀|é'), (S: '|'), (S: 'ok|tail') } v
                cross apply Parse<Parts>(v.S) p
                """,
            [3, 2],
            [0, 0],
            [2, 4]
        );
    }

    [TestMethod]
    public void SkippedDelimiter_StillRejectsMalformedRowsAndPreservesOuterNulls()
    {
        AssertQueryRows(
            Definition
                + """
                select Length(p.Body) as N
                from values { (S: 'bad'), (S: 'foo|'), (S: 'one|four') } v
                outer apply TryParse<Parts>(v.S) p
                """,
            [(object?)null],
            [0],
            [4]
        );
    }

    [TestMethod]
    public void ForwardedField_WithMixedConsumersKeepsItsString()
    {
        AssertQueryRows(
            Definition
                + """
                with messages as (select p.Body as Payload from values { (S: 'x|abc') } v cross apply Parse<Parts>(v.S) p)
                select m.Payload, Length(m.Payload) as N from messages m
                """,
            ["abc", 3]
        );
    }

    [TestMethod]
    public void TwoReadersOfOneSchema_KeepIndependentFieldRequirements()
    {
        AssertQueryRows(
            Definition
                + """
                select Length(a.Header) as N, b.Header, a.Body, Length(b.Body) as M
                from values { (S: 'ab|xyz') } v
                cross apply Parse<Parts>(v.S) a
                cross apply Parse<Parts>(v.S) b
                """,
            [2, "ab", "xyz", 3]
        );
    }

    [TestMethod]
    public void NonLengthConsumer_SeesTheOriginalString()
    {
        AssertQueryRows(
            Definition
                + """
                select ToUpper(p.Body) as UpperText, Length(p.Body) as N
                from values { (S: 'x|abc') } v cross apply Parse<Parts>(v.S) p
                """,
            ["ABC", 3]
        );
    }

    [TestMethod]
    public void FilterAndProjection_UseTheBoundLengthOfTheSameField()
    {
        AssertQueryRows(
            Definition
                + """
                select Length(p.Body) as N from values { (S: 'x|abc'), (S: 'y|d') } v
                cross apply Parse<Parts>(v.S) p where Length(p.Body) > 1
                """,
            [3]
        );
    }

    [TestMethod]
    public void ForwardedLength_ChoosesAReaderWithoutMaterializingEitherString()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Definition
                + """
                with messages as (select p.Body as Payload from #schema.first() f cross apply Parse<Parts>('x|abc') p)
                select Length(m.Payload) as N from messages m
                """,
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );

        StringAssert.Contains(inspection.PhysicalPlanText, "Body=Length");
        StringAssert.Contains(inspection.PhysicalPlanText, "Header=Discard");
        Assert.IsFalse(inspection.GeneratedCSharpCode.Contains(".Length<char>(", StringComparison.Ordinal));
    }
}
