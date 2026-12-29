using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class TextSliceCacheTests
{
    [TestMethod]
    public void ShortValuesAreOwnedAndComparedOrdinally()
    {
        var cache = new TextSliceCache();
        var input = "Łódź".ToCharArray();
        var first = cache.Materialize(input);
        input[0] = 'ł';
        var second = cache.Materialize(input);

        Assert.AreEqual("Łódź", first);
        Assert.AreEqual("łódź", second);
        Assert.AreSame(first, cache.Materialize("xŁódź!".AsSpan(1, 4)));
        Assert.AreSame(second, cache.Materialize("łódź"));
        Assert.AreEqual("", cache.Materialize([]));
        Assert.AreNotSame(first, cache.Materialize("Łódź"));
    }

    [TestMethod]
    public void LargeSlicesDoNotDisplaceShortValuesOrKeepBackingStorage()
    {
        var cache = new TextSliceCache();
        var saved = cache.Materialize(new string('m', 64));
        var large = new string('m', 65).ToCharArray();
        var copy = cache.Materialize(large);
        Assert.AreNotSame(copy, cache.Materialize(large));
        large[0] = 'x';

        Assert.AreEqual('m', copy[0]);
        Assert.AreSame(saved, cache.Materialize(large.AsSpan(1)));
    }
}
