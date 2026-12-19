using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Lexing;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Traversal;

namespace Musoq.Parser.Tests;

[TestClass]
public sealed class AstTraversalTests
{
    [TestMethod]
    public void AstChildren_ShouldReturnDirectNodeChildrenInDeclarationOrder()
    {
        var select = new SelectNode([new FieldNode(new IntegerNode(1), 0, "one")]);
        var from = new SchemaFromNode("test", "data", ArgsListNode.Empty, "d", typeof(object), 0);
        var where = new WhereNode(new BooleanNode(true));
        var query = new QueryNode(select, from, where, null, null, null, null);

        var children = AstChildren.Of(query);

        CollectionAssert.AreEqual(
            new[] { "Select", "From", "Where" },
            children.Select(static child => child.Path).ToArray()
        );
        CollectionAssert.AreEqual(
            new Node[] { select, from, where },
            children.Select(static child => child.Node).ToArray()
        );
    }

    [TestMethod]
    public void AstChildren_ShouldDescendThroughNodeLikeContainers()
    {
        var expression = new IntegerNode(42);
        var values = new ValuesFromNode([new ValuesRowNode([new ValuesFieldNode("answer", expression)])], "v");

        var children = AstChildren.Of(values);

        Assert.AreEqual(1, children.Count);
        Assert.AreEqual("Rows[0].Fields[0].Expression", children[0].Path);
        Assert.AreSame(expression, children[0].Node);
    }

    [TestMethod]
    public void AstWalker_ShouldVisitTreeDepthFirst()
    {
        var root = new RootNode(new AddNode(new IntegerNode(1), new IntegerNode(2)));
        var walker = new RecordingWalker();

        walker.Walk(root);

        CollectionAssert.AreEqual(
            new[] { nameof(RootNode), nameof(AddNode), nameof(IntegerNode), nameof(IntegerNode) },
            walker.VisitedTypes.ToArray()
        );
    }

    [TestMethod]
    public void Walker_ShouldReadPagingExpressionsWithoutReadingConstantValues()
    {
        var root = new Parser(new Lexer("select 1 from #A.entities() skip 1 take $limit", true)).ComposeAll();
        var walker = new RecordingWalker();
        walker.Walk(root);
        Assert.AreEqual(1, walker.VisitedTypes.Count(name => name == nameof(ParameterReferenceNode)));
    }

    [TestMethod]
    public void Walker_ShouldVisitInlineSwitchBodiesWithoutReadingReferenceOnlyNames()
    {
        var root = new Parser(new Lexer("text Rec { Content: switch { _ => chars[2] } }", true)).ComposeAll();
        var walker = new RecordingWalker();
        walker.Walk(root);
        Assert.AreEqual(2, walker.VisitedTypes.Count(name => name == nameof(TextFieldDefinitionNode)));
    }

    [TestMethod]
    public void Walker_ShouldVisitOccurrencesOnceEvenWhenTheyShareAnInstance()
    {
        var item = new IntegerNode(42);
        var array = new ArrayLiteralNode([item, item]);
        var record = new RecordLiteralNode([new RecordFieldNode("a", array)]);
        var walker = new RecordingWalker();
        walker.Walk(record);
        CollectionAssert.AreEqual(
            new[] { nameof(RecordLiteralNode), nameof(ArrayLiteralNode), nameof(IntegerNode), nameof(IntegerNode) },
            walker.VisitedTypes
        );
        Assert.AreEqual("Fields[0].Expression", AstChildren.Of(record).Single().Path);
    }

    [TestMethod]
    public void Walker_ShouldPruneSubtreesWithoutLeaveAndIgnoreNullRoots()
    {
        var node = new AddNode(new TakeNode(new IntegerNode(1)), new IntegerNode(2));
        var walker = new PruningWalker();
        walker.Walk(null);
        walker.Walk(node);
        CollectionAssert.AreEqual(
            new[] { "+AddNode", "+TakeNode", "+IntegerNode", "-IntegerNode", "-AddNode" },
            walker.Events
        );
    }

    [TestMethod]
    public void Walker_ShouldPreserveManagedExtensionsToParserNodes()
    {
        var first = new IntegerNode(3);
        var second = new IntegerNode(4);
        var children = AstChildren.Of(new CustomRoot(first, second));
        CollectionAssert.AreEquivalent(new Node[] { first, second }, children.Select(child => child.Node).ToArray());
    }

    [TestMethod]
    public void Walker_ShouldPreserveSourceOccurrencesInNestedQueries()
    {
        const string query =
            "with one as (select Value from stdin.TextBlock()), two as (select Value from one) select a.Value from two a inner join stdin.TextBlock() b on a.Value = b.Value";
        var root = new Parser(new Lexer(query, true)).ComposeAll();
        var walker = new SourceWalker();
        walker.Walk(root);
        CollectionAssert.AreEqual(new[] { "#stdin.TextBlock", "#stdin.TextBlock" }, walker.Sources);
    }

    [TestMethod]
    public void Children_ShouldKeepCasePairsTogetherAndVisitElseLast()
    {
        var items = Enumerable.Range(1, 5).Select(number => new IntegerNode(number)).ToArray();
        var expression = new CaseNode([(items[0], items[1]), (items[2], items[3])], items[4]);
        CollectionAssert.AreEqual(items, AstChildren.Of(expression).Select(child => child.Node).ToArray());
    }

    [TestMethod]
    public void Children_ShouldVisitSwitchDefaultOnlyThroughCases()
    {
        var fallback = new ByteArrayTypeNode(new IntegerNode(2));
        var selector = new BinarySwitchTypeNode("Kind", [new BinarySwitchCaseNode(null, "Raw", fallback)]);
        var children = AstChildren.Of(selector);
        CollectionAssert.AreEqual(
            new[] { "SelectorExpression", "Cases[0].BranchType" },
            children.Select(child => child.Path).ToArray()
        );
        Assert.AreSame(fallback, children[1].Node);
    }

    [TestMethod]
    public void Children_ShouldNeverMaterializeTypesToFindArrayElements()
    {
        var size = new IntegerNode(3);
        var element = new ThrowingByteArray(size);
        var array = new ArrayTypeNode(element, size);
        var walker = new RecordingWalker();
        walker.Walk(array);
        CollectionAssert.AreEqual(
            new[] { nameof(ArrayTypeNode), nameof(ThrowingByteArray), nameof(IntegerNode), nameof(IntegerNode) },
            walker.VisitedTypes
        );
    }

    private sealed class ThrowingByteArray(Node size) : ByteArrayTypeNode(size)
    {
        public override Type ClrType => throw new InvalidOperationException("Type discovery during traversal");
    }

    private sealed class CustomRoot(Node first, Node second) : RootNode(first)
    {
        public Node Extra { get; } = second;
    }

    private sealed class SourceWalker : AstWalker
    {
        public List<string> Sources { get; } = [];

        protected override bool Enter(Node node)
        {
            if (node is SchemaFromNode source)
                Sources.Add($"{source.Schema}.{source.Method}");
            return true;
        }
    }

    private sealed class PruningWalker : AstWalker
    {
        public List<string> Events { get; } = [];

        protected override bool Enter(Node node)
        {
            Events.Add("+" + node.GetType().Name);
            return node is not TakeNode;
        }

        protected override void Leave(Node node) => Events.Add("-" + node.GetType().Name);
    }

    private sealed class RecordingWalker : AstWalker
    {
        public List<string> VisitedTypes { get; } = [];

        protected override bool Enter(Node node)
        {
            VisitedTypes.Add(node.GetType().Name);
            return true;
        }
    }
}
