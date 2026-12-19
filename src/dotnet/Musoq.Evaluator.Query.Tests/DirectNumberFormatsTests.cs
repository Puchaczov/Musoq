using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime.Exceptions;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class DirectNumberFormatsTests : BasicEntityTestBase
{
    [TestMethod]
    public void BinaryLiteral_BasicTest()
    {
        TestMethodTemplate("0b1111", 15L);
    }

    [TestMethod]
    public void HexBinaryArithmetic_Addition()
    {
        TestMethodTemplate("0xFF + 0b101", 260L);
    }

    [TestMethod]
    public void MultiformatArithmetic_ComplexExpression()
    {
        TestMethodTemplate("0xFF + 0b101 + 0o7 + 42", 309L);
    }

    [TestMethod]
    public void HexSubtraction_BasicTest()
    {
        TestMethodTemplate("0xFF - 0x0A", 245L);
    }

    [TestMethod]
    public void CaseInsensitive_HexLiterals()
    {
        TestMethodTemplate("0XaB + 0xff", 426L);
    }

    [TestMethod]
    public void CaseInsensitive_BinaryLiterals()
    {
        TestMethodTemplate("0B101 + 0b010", 7L);
    }

    [TestMethod]
    public void CaseInsensitive_OctalLiterals()
    {
        TestMethodTemplate("0O77 + 0o01", 64L);
    }

    [TestMethod]
    public void HexMultiplication_Test()
    {
        TestMethodTemplate("0x10 * 0x2", 32L);
    }

    [TestMethod]
    public void BinaryDivision_Test()
    {
        TestMethodTemplate("0b1000 / 0b10", 4L);
    }

    [TestMethod]
    public void OctalModulo_Test()
    {
        TestMethodTemplate("0o17 % 0o5", 0L);
    }

    [TestMethod]
    public void ZeroValues_AllFormats()
    {
        TestMethodTemplate("0x0", 0L);
        TestMethodTemplate("0b0", 0L);
        TestMethodTemplate("0o0", 0L);
    }

    [TestMethod]
    public void ZeroValues_InArithmetic()
    {
        TestMethodTemplate("0x0 + 0b0 + 0o0", 0L);
        TestMethodTemplate("0xFF + 0x0", 255L);
        TestMethodTemplate("0b1111 - 0b0", 15L);
        TestMethodTemplate("0o77 * 0o0", 0L);
    }

    [TestMethod]
    public void OperatorPrecedence_MultiplicationFirst()
    {
        TestMethodTemplate("0x2 + 0x3 * 0x4", 14L);
    }

    [TestMethod]
    public void OperatorPrecedence_DivisionFirst()
    {
        TestMethodTemplate("0x10 + 0x8 / 0x2", 20L);
    }

    [TestMethod]
    public void Parentheses_OverridePrecedence()
    {
        TestMethodTemplate("(0x2 + 0x3) * 0x4", 20L);
    }

    [TestMethod]
    public void Associativity_LeftToRight()
    {
        TestMethodTemplate("0x10 - 0x5 - 0x2", 9L);
    }

    [TestMethod]
    public void NestedParentheses_ComplexExpression()
    {
        TestMethodTemplate("((0xFF + 0b101) * 0o2) / (0x4 + 0b100)", 65L);
    }

    [TestMethod]
    public void DeepNesting_ArithmeticExpression()
    {
        TestMethodTemplate("(((0x10 + 0b10) * 0o2) - (0xFF / 0x5)) / 0b11", -5L);
    }

    [TestMethod]
    public void SingleDigit_HexValues()
    {
        TestMethodTemplate("0x0", 0L);
        TestMethodTemplate("0x1", 1L);
        TestMethodTemplate("0x5", 5L);
        TestMethodTemplate("0xA", 10L);
        TestMethodTemplate("0xF", 15L);
    }

    [TestMethod]
    public void SingleDigit_BinaryValues()
    {
        TestMethodTemplate("0b0", 0L);
        TestMethodTemplate("0b1", 1L);
    }

    [TestMethod]
    public void SingleDigit_OctalValues()
    {
        TestMethodTemplate("0o0", 0L);
        TestMethodTemplate("0o1", 1L);
        TestMethodTemplate("0o7", 7L);
    }

    [TestMethod]
    public void LargeValues_Hexadecimal()
    {
        TestMethodTemplate("0xFFFF", 65535L);
        TestMethodTemplate("0xDEADBEEF", 3735928559L);
    }

    [TestMethod]
    public void LargeValues_Binary()
    {
        TestMethodTemplate("0b11111111", 255L);
        TestMethodTemplate("0b1111111111111111", 65535L);
    }

    [TestMethod]
    public void LargeValues_Octal()
    {
        TestMethodTemplate("0o777", 511L);
        TestMethodTemplate("0o177777", 65535L);
    }

    [TestMethod]
    public void MixedCase_AllVariations()
    {
        TestMethodTemplate("0xFF + 0Xff + 0xfF + 0xff", 1020L);
        TestMethodTemplate("0XFF + 0XfF + 0Xff + 0xff", 1020L);
    }

    [TestMethod]
    public void MixedCase_BinaryVariations()
    {
        TestMethodTemplate("0b101 + 0B101", 10L);
    }

    [TestMethod]
    public void MixedCase_OctalVariations()
    {
        TestMethodTemplate("0o77 + 0O77", 126L);
    }

    [TestMethod]
    public void CrossFormat_HexAndBinary_AllOperations()
    {
        TestMethodTemplate("0xFF + 0b101", 260L);
        TestMethodTemplate("0xFF - 0b101", 250L);
        TestMethodTemplate("0x10 * 0b10", 32L);
        TestMethodTemplate("0x10 / 0b10", 8L);
        TestMethodTemplate("0xFF % 0b101", 0L);
    }

    [TestMethod]
    public void CrossFormat_HexAndOctal_AllOperations()
    {
        TestMethodTemplate("0xFF + 0o77", 318L);
        TestMethodTemplate("0xFF - 0o77", 192L);
        TestMethodTemplate("0x10 * 0o2", 32L);
        TestMethodTemplate("0x10 / 0o2", 8L);
        TestMethodTemplate("0xFF % 0o77", 3L);
    }

    [TestMethod]
    public void CrossFormat_BinaryAndOctal_AllOperations()
    {
        TestMethodTemplate("0b11111111 + 0o77", 318L);
        TestMethodTemplate("0b11111111 - 0o77", 192L);
        TestMethodTemplate("0b10000 * 0o2", 32L);
        TestMethodTemplate("0b10000 / 0o2", 8L);
        TestMethodTemplate("0b11111111 % 0o77", 3L);
    }

    [TestMethod]
    public void MixedWithRegularIntegers_Addition()
    {
        TestMethodTemplate("0xFF + 1", 256L);
        TestMethodTemplate("1 + 0xFF", 256L);
        TestMethodTemplate("0b101 + 10", 15L);
        TestMethodTemplate("10 + 0b101", 15L);
        TestMethodTemplate("0o77 + 5", 68L);
        TestMethodTemplate("5 + 0o77", 68L);
    }

    [TestMethod]
    public void MixedWithRegularIntegers_ComplexExpressions()
    {
        TestMethodTemplate("(0xFF + 1) * (0b101 - 2)", 768L);
        TestMethodTemplate("100 - (0xFF - 0b101) + 0o10", -142L);
    }

    [TestMethod]
    public void DivisionByZero_ShouldHandleCorrectly()
    {
        var sources = new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = [new BasicEntity("zero")] };
        var failure = Assert.ThrowsExactly<MusoqQueryException>(() =>
        {
            using var query = CreateAndRunVirtualMachine("select 0xFF / 0x0 from #A.Entities()", sources);
        });

        AssertSingleError(failure, DiagnosticCode.MQ3008_DivisionByZero, DiagnosticPhase.Bind);
    }

    [TestMethod]
    public void DivisionByZero_FromSourceValue_ShouldFailDuringExecution()
    {
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity("zero") { Id = 0 }],
        };
        using var query = CreateAndRunVirtualMachine(
            "select 0xFF / e.Id from #A.Entities() e",
            sources,
            new CompilationOptions(parallelizationMode: ParallelizationMode.None)
        );

        var failure = Assert.ThrowsExactly<QueryExecutionException>(() =>
        {
            using var result = query.RunTable(TestContext.CancellationToken);
            _ = result.Count;
        });

        Assert.IsNotNull(failure.Envelope);
        Assert.AreEqual("RowEnumeration", failure.ExecutionPhase);
        Assert.AreEqual(DiagnosticSeverity.Error, failure.Envelope.Severity);
        Assert.IsInstanceOfType<DivideByZeroException>(failure.InnerException);
    }

    [TestMethod]
    public void NegativeResults_SubtractionOperations()
    {
        TestMethodTemplate("0x5 - 0x10", -11L);
        TestMethodTemplate("0b101 - 0b1111", -10L);
        TestMethodTemplate("0o7 - 0o77", -56L);
    }

    [TestMethod]
    public void ChainedOperations_SameFormat()
    {
        TestMethodTemplate("0xFF + 0xFF + 0xFF", 765L);
        TestMethodTemplate("0b101 * 0b10 * 0b11", 30L);
        TestMethodTemplate("0o77 - 0o7 - 0o7", 49L);
    }

    [TestMethod]
    public void ChainedOperations_MixedFormats()
    {
        TestMethodTemplate("0xFF + 0b101 + 0o77 + 42 + 1", 366L);
        TestMethodTemplate("0xFF * 0b10 / 0o4 + 1", 128L);
    }

    [TestMethod]
    public void PowersOfTwo_AllFormats()
    {
        TestMethodBatchTemplate(
            ("0x1", 1L),
            ("0x2", 2L),
            ("0x4", 4L),
            ("0x8", 8L),
            ("0x10", 16L),
            ("0x20", 32L),
            ("0x40", 64L),
            ("0x80", 128L),
            ("0x100", 256L),
            ("0b1", 1L),
            ("0b10", 2L),
            ("0b100", 4L),
            ("0b1000", 8L),
            ("0b10000", 16L),
            ("0b100000", 32L),
            ("0b1000000", 64L),
            ("0b10000000", 128L),
            ("0b100000000", 256L),
            ("0o1", 1L),
            ("0o2", 2L),
            ("0o4", 4L),
            ("0o10", 8L),
            ("0o20", 16L),
            ("0o40", 32L),
            ("0o100", 64L),
            ("0o200", 128L),
            ("0o400", 256L)
        );
    }

    [TestMethod]
    public void BoundaryValues_MaxSingleDigits()
    {
        TestMethodTemplate("0xF", 15L);
        TestMethodTemplate("0b1", 1L);
        TestMethodTemplate("0o7", 7L);
    }

    [TestMethod]
    public void BoundaryValues_Operations()
    {
        TestMethodTemplate("0xF + 0x1", 16L);
        TestMethodTemplate("0b1 + 0b1", 2L);
        TestMethodTemplate("0o7 + 0o1", 8L);
    }

    [TestMethod]
    public void FormatEquivalence_SameValues()
    {
        TestMethodTemplate("0xF", 15L);
        TestMethodTemplate("0b1111", 15L);
        TestMethodTemplate("0o17", 15L);

        TestMethodTemplate("0xFF", 255L);
        TestMethodTemplate("0b11111111", 255L);
        TestMethodTemplate("0o377", 255L);
    }

    [TestMethod]
    public void FormatEquivalence_ArithmeticResults()
    {
        TestMethodTemplate("0xF + 0x1", 16L);
        TestMethodTemplate("0b1111 + 0b1", 16L);
        TestMethodTemplate("0o17 + 0o1", 16L);
        TestMethodTemplate("15 + 1", 16);
    }

    [TestMethod]
    public void HexadecimalOverflow_TooLargeForLong()
    {
        var ex = Assert.Throws<MusoqQueryException>(() => TestMethodTemplate("0xFFFFFFFFFFFFFFFF1", 0L));

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void BinaryOverflow_TooLargeForLong()
    {
        var ex = Assert.Throws<MusoqQueryException>(() =>
            TestMethodTemplate("0b11111111111111111111111111111111111111111111111111111111111111111", 0L)
        );

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void OctalOverflow_TooLargeForLong()
    {
        var ex = Assert.Throws<MusoqQueryException>(() => TestMethodTemplate("0o7777777777777777777777", 0L));

        AssertErrorEnvelope(
            ex,
            DiagnosticCode.MQ1009_NumericLiteralOutOfRange,
            DiagnosticPhase.Parse,
            "outside the supported range"
        );
        AssertHasGuidance(ex);
    }

    [TestMethod]
    public void MaximumValidValues_HexBinaryOctal()
    {
        TestMethodTemplate("0x7FFFFFFFFFFFFFFF", 9223372036854775807L);
        TestMethodTemplate("0b111111111111111111111111111111111111111111111111111111111111111", 9223372036854775807L);
        TestMethodTemplate("0o777777777777777777777", 9223372036854775807L);
    }

    [TestMethod]
    public void BoundaryValues_IntToLongTransition()
    {
        TestMethodTemplate("0x7FFFFFFF", 2147483647L);
        TestMethodTemplate("0x80000000", 2147483648L);
        TestMethodTemplate("0b1111111111111111111111111111111", 2147483647L);
        TestMethodTemplate("0b10000000000000000000000000000000", 2147483648L);
        TestMethodTemplate("0o17777777777", 2147483647L);
        TestMethodTemplate("0o20000000000", 2147483648L);
    }

    [TestMethod]
    public void EdgeCases_ZeroAndOne()
    {
        TestMethodTemplate("0x0", 0L);
        TestMethodTemplate("0b0", 0L);
        TestMethodTemplate("0o0", 0L);
        TestMethodTemplate("0x1", 1L);
        TestMethodTemplate("0b1", 1L);
        TestMethodTemplate("0o1", 1L);
    }

    [TestMethod]
    public void MinimumValidValues_HexBinaryOctal()
    {
        TestMethodTemplate("0x8000000000000000", -9223372036854775808L);
        TestMethodTemplate("0b1000000000000000000000000000000000000000000000000000000000000000", -9223372036854775808L);
        TestMethodTemplate("0o1000000000000000000000", -9223372036854775808L);
    }

    [TestMethod]
    public void NegativeRepresentations_TwosComplement()
    {
        TestMethodTemplate("0xFFFFFFFFFFFFFFFF", -1L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFE", -2L);
        TestMethodTemplate("0x8000000000000001", -9223372036854775807L);

        TestMethodTemplate("0b1111111111111111111111111111111111111111111111111111111111111111", -1L);
        TestMethodTemplate("0b1111111111111111111111111111111111111111111111111111111111111110", -2L);

        TestMethodTemplate("0o1777777777777777777777", -1L);
        TestMethodTemplate("0o1777777777777777777776", -2L);
    }

    [TestMethod]
    public void UnderflowArithmetic_Operations()
    {
        TestMethodTemplate("0x8000000000000000 + 0x1", -9223372036854775807L);
        TestMethodTemplate("0x8000000000000001 - 0x1", -9223372036854775808L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFF + 0x1", 0L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFE + 0x2", 0L);
    }

    [TestMethod]
    public void UnderflowBoundaryValues_CrossFormat()
    {
        TestMethodTemplate("0x8000000000000000 + 0b1", -9223372036854775807L);
        TestMethodTemplate("0o1000000000000000000000 + 0x1", -9223372036854775807L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFF + 0b1", 0L);
    }

    [TestMethod]
    public void SignedValueInterpretation_ConsistencyTests()
    {
        TestMethodTemplate("0x80000000", 2147483648L);
        TestMethodTemplate("0b10000000000000000000000000000000", 2147483648L);
        TestMethodTemplate("0o20000000000", 2147483648L);

        TestMethodTemplate("0xFFFFFFFF", 4294967295L);
        TestMethodTemplate("0b11111111111111111111111111111111", 4294967295L);
        TestMethodTemplate("0o37777777777", 4294967295L);

        TestMethodTemplate("0x8000000000000000", -9223372036854775808L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFF", -1L);
        TestMethodTemplate("0xFFFFFFFFFFFFFFFE", -2L);
    }
}
