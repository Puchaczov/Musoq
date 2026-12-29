using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Plugins.Tests;

[TestClass]
public sealed class AverageKernelTests
{
    [TestMethod]
    public void FloatingPointPartialsIgnoreMissingValuesAndMergeNonemptyCounts()
    {
        var left = new AvgAggregateKernel<float>.State();
        var right = new AvgAggregateKernel<float>.State();
        AvgAggregateKernel<float>.Set(ref left, null);
        AvgAggregateKernel<float>.Merge(ref left, in right);
        Assert.IsNull(AvgAggregateKernel<float>.Get(in left));

        AvgAggregateKernel<float>.Set(ref left, 1f);
        AvgAggregateKernel<float>.Set(ref right, 2f);
        AvgAggregateKernel<float>.Set(ref right, 6f);
        AvgAggregateKernel<float>.Merge(ref left, in right);
        Assert.AreEqual(3f, AvgAggregateKernel<float>.Get(in left));
        Assert.AreEqual(3L, left.Count);
    }

    [TestMethod]
    public void ConcreteIntegralAverageOperations_ShouldPreserveAverageAndCount()
    {
        var state = new AverageKernel<int, decimal>.State();
        AverageKernel<int, decimal>.Set(ref state, 0);
        AverageKernel<int, decimal>.Set(ref state, 50);
        AverageKernel<int, decimal>.Set(ref state, 100);

        Assert.AreEqual(50m, AverageKernel<int, decimal>.Get(in state));
        Assert.AreEqual(3L, state.Count);
    }
}
