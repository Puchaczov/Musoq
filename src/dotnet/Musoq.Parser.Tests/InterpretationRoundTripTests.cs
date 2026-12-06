using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Lexing;
using Musoq.Parser.Nodes;

namespace Musoq.Parser.Tests;

[TestClass]
public sealed class InterpretationRoundTripTests
{
    [TestMethod]
    [DataRow("eof")]
    [DataRow("Items[-1].Code = 0")]
    public void NamedRecordRepeatPreservesItsTypeAndStopCondition(string stop)
    {
        var query = $$"""
            binary Item { Code: byte };
            binary Tail { Items: Item repeat until {{stop}} };
            select 1 from system.dual()
            """;
        var parsed = Parse(query);
        var rendered = parsed.ToString();

        StringAssert.Contains(rendered, "Item repeat until");
        Assert.AreEqual(parsed.Id, Parse(rendered).Id);
    }

    [TestMethod]
    public void QualifiedCollectionSubscriptPreservesTheComputedIndex()
    {
        const string query = "select r.Bytes[r.Offset + 1] as Item from test.rows() r";
        var parsed = Parse(query);

        Assert.AreEqual(parsed.Id, Parse(parsed.ToString()).Id);
    }

    private static RootNode Parse(string query)
    {
        var lexer = new Lexer(query, true);
        var root = new Parser(lexer).ComposeAll();
        ParserContractAssertions.AssertCompleteScript(root, lexer);
        return root;
    }
}
