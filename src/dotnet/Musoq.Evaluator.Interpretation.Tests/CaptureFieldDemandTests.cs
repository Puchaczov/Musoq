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
        StringAssert.Contains(inspection.PhysicalPlanText, "[span captures: Tokens]");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "SkipPreparedPatternStatus(");
        StringAssert.Contains(inspection.GeneratedCSharpCode, "RightPart = __musoqCaptureText");
        Assert.IsFalse(inspection.GeneratedCSharpCode.Contains(".LeftPart =", StringComparison.Ordinal));
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("ReadPreparedPatternMatchStatus(", StringComparison.Ordinal)
        );
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("LeftPart = GetPreparedCapture(", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void RequiredCaptureWithLiteralSuffixUsesTheValidatedMatchRange()
    {
        const string schema = @"text Item { Part: pattern r'(?<Key>[a-z]*)\.\.' capture (Key), Tail: rest };";
        var inspection = InstanceCreator.CompileForInspection(
            schema + " select p.Part.Key from #schema.first() f cross apply Parse<Item>('key..tail') p",
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "Key = __musoqCaptureText");
        AssertQueryRows(
            schema
                + """
                 select p.Part.Key, p.Tail from values { (S: 'abc..東'), (S: '..x'), (S: 'ab.c') } v
                 cross apply TryParse<Item>(v.S) p
                """,
            ["abc", "東"],
            ["", "x"]
        );
    }

    [TestMethod]
    public void FirstCapture_StopsAtTheFirstSeparator()
    {
        AssertQueryRows(
            """
            text Parts { Tokens: pattern r'(?<Key>[^=]*)=(?<Value>.*)' capture (Value, Key) };
            select p.Tokens.Key from values { (S: 'a=b=c'), (S: '=b') } v cross apply Parse<Parts>(v.S) p
            """,
            ["a"],
            [""]
        );
    }

    [TestMethod]
    public void DelimitedCaptures_RespectDeclarationOrderAndMatchedRegion()
    {
        AssertQueryRows(
            """
            text Parts {
              Header: pattern r'(?<Verb>[A-Z]+) (?<Code>[0-9]+)' capture (Code, Verb),
              Tokens: pattern r'(?<Prefix>[a-z]*)\|(?<Number>\d+)\|(?<Suffix>.*)' capture (Suffix, Number, Prefix)
            };
            select p.Header.Code, p.Tokens.Number, p.Tokens.Suffix
            from values { (S: 'GET 12abc|34|tail|end'), (S: 'PUT 56|78|'), (S: 'NO 90|bad|tail') } v
            cross apply TryParse<Parts>(v.S) p
            """,
            ["12", "34", "tail|end"],
            ["56", "78", ""]
        );
    }

    [TestMethod]
    public void AmbiguousSeparator_UsesOriginalGreedyCaptures()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Definition.Replace("[a-z]", "[a-z:]", StringComparison.Ordinal)
                + " select p.Tokens.RightPart from #schema.first() f cross apply Parse<Parts>('abc:def:123') p",
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "RightPart = GetPreparedCapture(");
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("LeftPart = GetPreparedCapture(", StringComparison.Ordinal)
        );
        AssertQueryRows(
            """
            text Parts { Tokens: pattern r'(?<LeftPart>[a-z:]+):(?<RightPart>.*)' capture (LeftPart, RightPart) };
            select p.Tokens.RightPart from values { (S: 'abc:def:123') } v cross apply Parse<Parts>(v.S) p
            """,
            ["123"]
        );
    }

    [TestMethod]
    public void NoProjectedCaptures_ConsumesTheOriginalPatternWithoutCreatingAMatch()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Definition + " select 1 as Value from #schema.first() f cross apply TryParse<Parts>('abc:123') p",
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        StringAssert.Contains(inspection.GeneratedCSharpCode, "SkipPreparedPatternStatus(");
        Assert.IsFalse(
            inspection.GeneratedCSharpCode.Contains("ReadPreparedPatternMatchStatus(", StringComparison.Ordinal)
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
