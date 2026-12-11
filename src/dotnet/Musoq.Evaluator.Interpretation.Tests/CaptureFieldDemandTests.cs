using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class CaptureFieldDemandTests : BasicEntityTestBase
{
    private const string Definition = """
        text Parts { Tokens: pattern r'(?<LeftPart>[a-z]+):(?<RightPart>[0-9]+)' capture (LeftPart, RightPart) };
        """;

    [TestMethod]
    public void SingleGroup_ExtractsOnlyTheProjectedSlot()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Definition + " select p.Tokens.RightPart from #schema.first() f cross apply Parse<Parts>('abc:123') p",
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "RightPart = GetPreparedCapture(");
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("LeftPart = GetPreparedCapture(", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void ForwardedCapture_ReturnsTheRequestedGroup()
    {
        AssertQueryRows(
            Definition
                + """
                 with parsed as (select p.Tokens as T from values { (S: 'abc:123') } v cross apply Parse<Parts>(v.S) p)
                 select x.T.RightPart from parsed x
                """,
            ["123"]
        );
    }

    [TestMethod]
    public void UnusedPrefixGroup_StillConstrainsTheMatch()
    {
        AssertQueryRows(
            """
            text Parts { Tokens: pattern r'(?<Prefix>[a-z]+):abc-(?<Digits>[0-9]+)' capture (Prefix, Digits) };
            select p.Tokens.Digits from values { (S: 'abc:abc-123'), (S: 'abc:def-456') } v
            cross apply TryParse<Parts>(v.S) p
            """,
            ["123"]
        );
    }

    [TestMethod]
    public void OptionalAndRepeatedGroups_PreserveEmptyAndLastValues()
    {
        AssertQueryRows(
            """
            text Parts { Tokens: pattern r'(?<Prefix>[a-z]+)?:(?<Digit>[0-9])+(?<Suffix>!)' capture (Prefix, Digit, Suffix) };
            select p.Tokens.Prefix, p.Tokens.Digit from values { (S: ':123!') } v
            cross apply Parse<Parts>(v.S) p
            """,
            ["", "3"]
        );
    }

    [TestMethod]
    public void MultipleReaders_KeepAllRequiredGroups()
    {
        AssertQueryRows(
            Definition
                + """
                 select a.Tokens.RightPart, b.Tokens.LeftPart from values { (S: 'abc:123') } v
                 cross apply Parse<Parts>(v.S) a cross apply Parse<Parts>(v.S) b
                """,
            ["123", "abc"]
        );
    }

    [TestMethod]
    public void NoProjectedCaptures_StillRejectsInvalidInput()
    {
        AssertQueryRows(
            Definition
                + """
                 select v.S from values { (S: 'abc:123'), (S: 'invalid') } v cross apply TryParse<Parts>(v.S) p
                """,
            ["abc:123"]
        );
    }
}
