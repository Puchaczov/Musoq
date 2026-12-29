using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Schema.Interpreters;

namespace Musoq.Schema.Tests;

public partial class TextInterpreterBaseTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    [DataRow(16)]
    [DataRow(31)]
    [DataRow(128)]
    public void TokenAndWhitespace_ConsumeOnlyGrammarSeparators(int length)
    {
        var interpreter = new TestTextInterpreter();
        var word = new string('x', length) + "\u00a0\v\f";
        var text = word + "\t\r\n" + new string(' ', length) + "tail";

        Assert.AreEqual(word, interpreter.TestReadToken(text.AsSpan()));
        Assert.AreEqual(word.Length, interpreter.GetPosition());
        interpreter.TestSkipWhitespace(text.AsSpan(), true);
        Assert.AreEqual("tail", interpreter.TestReadToken(text.AsSpan()));
        Assert.AreEqual(text.Length, interpreter.GetPosition());
    }
}
