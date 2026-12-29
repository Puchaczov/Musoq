using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Schema.Interpreters;

namespace Musoq.Schema.Tests;

public partial class BytesInterpreterBaseTests
{
    [TestMethod]
    public void ReadBits_ShortFieldsPreserveTheNextBitAndTruncationPosition()
    {
        byte[] bytes = [0x93, 0xDA, 0x49];
        for (var start = 0; start < 8; start++)
        for (var width = 1; width <= 16; width++)
        {
            var reader = new TestBytesInterpreter();
            reader.SetBitOffset(start);
            var expected = (0x49DA93UL >> start) & ((1UL << width) - 1);
            Assert.AreEqual(expected, reader.TestReadBits(bytes, width));
            Assert.AreEqual((start + width) / 8, reader.GetPosition());
            Assert.AreEqual((0x49DA93UL >> (start + width)) & 1, reader.TestReadBits(bytes, 1));
        }

        var truncated = new TestBytesInterpreter();
        truncated.SetBitOffset(6);
        Assert.Throws<ParseException>(() => truncated.TestReadBits([1], 3));
        Assert.AreEqual(1, truncated.GetPosition());
    }
}
