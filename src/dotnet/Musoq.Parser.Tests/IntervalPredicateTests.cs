using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Lexing;

namespace Musoq.Parser.Tests;

[TestClass]
public sealed class IntervalPredicateTests
{
    [TestMethod]
    [DataRow("(1, 2) overlaps (2, 4)")]
    [DataRow("not ((1, 2) OvErLaPs (2, 4)) or true")]
    [DataRow("(a.Id, a.Id + 2) overlaps(1, 3) and a.Id > 0")]
    [DataRow("(a.Id, Coalesce(a.Id, 0)) overlaps (1, 2)")]
    [DataRow("a.Period overlaps b.Period")]
    [DataRow("(1,2) overlaps a.Period")]
    [DataRow("a.Period overlaps (1,2)")]
    [DataRow("Interval(1,2) overlaps Interval(2,3)")]
    [DataRow("a.overlaps")]
    [DataRow("(a.Id + 2) * 3")]
    public void ContextualPredicate_ShouldPreserveExpressionSyntax(string expression)
    {
        var parsed = Parse(expression);
        Assert.IsTrue(parsed.Success, parsed.FormatDiagnostics());
    }

    [TestMethod]
    [DataRow("(1,) overlaps (2,3)")]
    [DataRow("(1,2,3) overlaps (2,3)")]
    [DataRow("(1) overlaps (2,3)")]
    [DataRow("(1,2) overlaps 3")]
    [DataRow("(1,2) overlaps (3)")]
    [DataRow("(1,2) overlaps (3,4,5)")]
    [DataRow("(1,2) overlaps (3,4) overlaps (5,6)")]
    public void InvalidPair_ShouldLocateMistakeAndExplainRepair(string expression)
    {
        var parsed = Parse(expression);
        Assert.IsFalse(parsed.Success);
        var issue = parsed.Diagnostics.First();
        Assert.AreEqual(2049, (int)issue.Code, parsed.FormatDiagnostics());
        Assert.IsTrue(issue.Span.Start >= 7);
        Assert.IsNotEmpty(issue.SuggestedFixes);
    }

    [TestMethod]
    [DataRow("(1,2) 'overlaps' (3,4)")]
    [DataRow("(1,2) [overlaps] (3,4)")]
    public void LiteralOrDelimitedName_ShouldNotActAsOperator(string expression)
    {
        Assert.IsFalse(Parse(expression).Success);
    }

    private static ParseResult Parse(string expression)
    {
        var lexer = new Lexer($"select {expression} from #A.Entities() a", true, recoverOnError: true);
        return new Parser(lexer, lexer.Diagnostics).ParseWithDiagnostics();
    }
}
