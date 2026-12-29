using System;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Schema.Interpreters;

namespace Musoq.Schema.Tests;

public partial class BytesInterpreterBaseTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ReadNullTerminatedString_UsesFieldRelativeUtf16Alignment(bool bigEndian)
    {
        var interpreter = new TestBytesInterpreter();
        var encoding = bigEndian ? Encoding.BigEndianUnicode : Encoding.Unicode;
        var word = new string('A', 63) + "\u0100A";
        byte[] field = [7, .. encoding.GetBytes(word + "\0ignored"), 0xff];
        interpreter.SetPosition(1);

        Assert.AreEqual(word, interpreter.TestReadNullTerminatedString(field, field.Length - 1, encoding));
        Assert.AreEqual(field.Length, interpreter.GetPosition());
    }

    [TestMethod]
    public void ReadNullTerminatedString_OddUnterminatedUtf16FailsWithoutAdvancing()
    {
        var interpreter = new TestBytesInterpreter();
        byte[] field = [.. Encoding.Unicode.GetBytes(new string('A', 64)), 0];

        var failure = Assert.ThrowsExactly<ParseException>(() =>
            interpreter.TestReadNullTerminatedString(field, field.Length, Encoding.Unicode)
        );
        Assert.AreEqual(ParseErrorCode.EncodingError, failure.ErrorCode);
        Assert.AreEqual(0, interpreter.GetPosition());
    }
}
