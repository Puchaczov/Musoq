using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.Tests.IR;

[TestClass]
public sealed class PairedRangePlanningTests
{
    private static readonly ColumnRef LeftStart = new("a", "Lo", typeof(int));
    private static readonly ColumnRef LeftEnd = new("a", "Hi", typeof(int));
    private static readonly ColumnRef RightStart = new("b", "Lo", typeof(int));
    private static readonly ColumnRef RightEnd = new("b", "Hi", typeof(int));

    [TestMethod]
    [DataRow(BinaryOpKind.LessThan, BinaryOpKind.GreaterThan)]
    [DataRow(BinaryOpKind.LessOrEqual, BinaryOpKind.GreaterOrEqual)]
    public void ReversedAndReorderedComparisons_ShouldRetainBothBounds(BinaryOpKind less, BinaryOpKind greater)
    {
        var residual = Compare(BinaryOpKind.NotEqual, LeftStart, RightStart);
        var predicate = And(Compare(less, RightStart, LeftEnd), And(residual, Compare(greater, RightEnd, LeftStart)));
        var expected = new PairedRangeKeys(new(LeftStart, RightEnd, less), new(LeftEnd, RightStart, greater));

        Assert.AreEqual(expected, Normalize(predicate));
    }

    [TestMethod]
    public void RepeatedProbe_ShouldKeepDifferentInclusivity()
    {
        var predicate = And(
            Compare(BinaryOpKind.GreaterOrEqual, LeftStart, RightStart),
            Compare(BinaryOpKind.LessThan, LeftStart, RightEnd)
        );
        var expected = new PairedRangeKeys(
            new(LeftStart, RightEnd, BinaryOpKind.LessThan),
            new(LeftStart, RightStart, BinaryOpKind.GreaterOrEqual)
        );

        Assert.AreEqual(expected, Normalize(predicate));
    }

    [TestMethod]
    public void Alternatives_ShouldNotSupplyRequiredKeys()
    {
        var predicate = Compare(
            BinaryOpKind.Or,
            Compare(BinaryOpKind.LessThan, LeftStart, RightEnd),
            Compare(BinaryOpKind.GreaterThan, LeftEnd, RightStart)
        );

        Assert.IsNull(Normalize(predicate));
    }

    [TestMethod]
    public void SameInputComparison_ShouldNotSupplySecondKey()
    {
        var predicate = And(
            Compare(BinaryOpKind.LessThan, LeftStart, RightEnd),
            Compare(BinaryOpKind.GreaterThan, LeftEnd, LeftStart)
        );

        Assert.IsNull(Normalize(predicate));
    }

    [TestMethod]
    public void MixedSourceExpression_ShouldNotSupplySecondKey()
    {
        var mixed = new BinaryOp(BinaryOpKind.Add, LeftEnd, RightEnd, typeof(int));
        var predicate = And(
            Compare(BinaryOpKind.LessThan, LeftStart, RightEnd),
            Compare(BinaryOpKind.GreaterThan, mixed, RightStart)
        );

        Assert.IsNull(Normalize(predicate));
    }

    [TestMethod]
    public void CompositePartitions_ShouldNormalizeSidesAndRetainOriginalResidual()
    {
        var left = new ColumnRef("a", "GroupId", typeof(int?));
        var right = new ColumnRef("b", "GroupId", typeof(int?));
        var predicate = And(
            Compare(BinaryOpKind.Equal, right, left),
            And(
                Compare(BinaryOpKind.Equal, LeftStart, RightStart),
                And(Overlapping(), Compare(BinaryOpKind.NotEqual, LeftEnd, RightEnd))
            )
        );
        var candidate = Analyze(predicate);
        Assert.IsNotNull(candidate);
        CollectionAssert.AreEqual(new IrExpression[] { left, LeftStart }, candidate.LeftPartitions);
        CollectionAssert.AreEqual(new IrExpression[] { right, RightStart }, candidate.RightPartitions);
        Assert.AreSame(predicate, candidate.Residual);
    }

    [TestMethod]
    public void VolatileResidual_ShouldPreventCandidatePruning()
    {
        var value = LeftEnd with { Stability = Musoq.Schema.ColumnStability.Volatile };
        var predicate = And(Overlapping(), Compare(BinaryOpKind.NotEqual, value, RightStart));
        Assert.IsNull(Analyze(predicate));
    }

    [TestMethod]
    public void ThrowingExpression_ShouldPreventEarlyEvaluation()
    {
        var quotient = new BinaryOp(BinaryOpKind.Divide, LeftEnd, LeftStart, typeof(int));
        var predicate = And(Overlapping(), Compare(BinaryOpKind.GreaterThan, quotient, RightStart));
        Assert.IsNull(Analyze(predicate));
    }

    [TestMethod]
    public void AdditionalRange_ShouldRemainInResidual()
    {
        var predicate = And(Overlapping(), Compare(BinaryOpKind.LessOrEqual, LeftEnd, RightEnd));
        var candidate = Analyze(predicate);
        Assert.IsNotNull(candidate);
        Assert.AreSame(predicate, candidate.Residual);
        Assert.AreEqual(RightEnd, candidate.Keys.Upper.RightKey);
    }

    [TestMethod]
    public void UnrelatedAlias_ShouldNotBecomeAnIndexKey()
    {
        var predicate = And(Overlapping(), Compare(BinaryOpKind.Equal, LeftEnd, new ColumnRef("c", "Id", typeof(int))));
        Assert.IsNull(Analyze(predicate));
    }

    [TestMethod]
    public void IntegralOffset_ShouldPreserveComputedKey()
    {
        var offset = new BinaryOp(BinaryOpKind.Add, RightEnd, new Literal(2, typeof(int)), typeof(int));
        var predicate = And(
            Compare(BinaryOpKind.LessThan, LeftStart, offset),
            Compare(BinaryOpKind.GreaterThan, LeftEnd, RightStart)
        );

        Assert.AreEqual(offset, Analyze(predicate)?.Keys.Upper.RightKey);
    }

    private static BinaryOp Overlapping() =>
        And(
            Compare(BinaryOpKind.LessThan, LeftStart, RightEnd),
            Compare(BinaryOpKind.GreaterThan, LeftEnd, RightStart)
        );

    private static PairedRangeCandidate? Analyze(IrExpression expression) =>
        PhysicalStrategyRules.AnalyzePairedRange(expression, ["a"], ["b"], out _);

    private static PairedRangeKeys? Normalize(IrExpression expression) =>
        PhysicalStrategyRules.FindPairedRangeKeys(expression, ["a"], ["b"]);

    private static BinaryOp And(IrExpression first, IrExpression second) => Compare(BinaryOpKind.And, first, second);

    private static BinaryOp Compare(BinaryOpKind kind, IrExpression left, IrExpression right) =>
        new(kind, left, right, typeof(bool));
}
