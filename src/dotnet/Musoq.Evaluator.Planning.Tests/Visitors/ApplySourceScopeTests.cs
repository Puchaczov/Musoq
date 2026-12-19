using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Utils;
using Musoq.Evaluator.Visitors;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Parser.Tokens;

namespace Musoq.Evaluator.Tests.Visitors;

[TestClass]
public sealed class ApplySourceScopeTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RewritingAndCloningInterpretationShouldPreserveDeclarationScope(bool methodSource)
    {
        var active = new Scope(null, 0);
        var original = new Scope(null, 0);
        var args = new ArgsListNode([new StringNode("alpha")]);
        var method = new AccessMethodNode(new GenericFunctionToken("Parse", "Word", TextSpan.Empty), args, null, false);
        FromNode source = methodSource
            ? new Parser.AccessMethodFromNode("c", "t", method, typeof(string)) { DeclarationScope = original }
            : new AliasedFromNode("Parse", args, "c", typeof(string), 0, "Word");
        source.WithSpan(new TextSpan(5, 15)).WithFullSpan(new TextSpan(4, 17));
        var apply = new ApplyFromNode(
            new InMemoryTableFromNode("Words", "t", typeof(object)),
            source,
            ApplyType.Cross,
            typeof(object)
        );
        var visitor = new InterpretationRecorder();

        apply.Accept(new RewriteQueryTraverseVisitor(visitor, new ScopeWalker(active)));

        var rewritten = visitor.Source;
        Assert.IsNotNull(rewritten);
        var expected = methodSource ? original : active;
        Assert.AreSame(expected, Parser.IScopedSource.GetDeclarationScope(rewritten));
        Assert.AreEqual(source.ReturnType, rewritten.ReturnType);
        Assert.AreEqual(source.Span, rewritten.Span);
        Assert.AreEqual(source.FullSpan, rewritten.FullSpan);

        var clone = new SourceCloner().Clone(rewritten);
        Assert.AreNotSame(rewritten, clone);
        Assert.AreSame(expected, Parser.IScopedSource.GetDeclarationScope(clone));
        Assert.AreEqual(rewritten.ReturnType, clone.ReturnType);
        Assert.AreEqual(source.Span, clone.Span);
        Assert.AreEqual(source.FullSpan, clone.FullSpan);
    }

    [TestMethod]
    public void CloningMethodSourceShouldKeepScopeAndSpansAndUseClonedMethod()
    {
        var scope = new Scope(null, 0);
        var method = new AccessMethodNode(new FunctionToken("Split", TextSpan.Empty), ArgsListNode.Empty, null, false);
        var source = new Parser.AccessMethodFromNode("c", "t", method, typeof(string[])) { DeclarationScope = scope };
        source.WithSpan(new TextSpan(3, 10)).WithFullSpan(new TextSpan(2, 12));

        var clone = new SourceCloner().Clone(source);

        Assert.IsInstanceOfType<AccessMethodFromNode>(clone);
        Assert.AreNotSame(method, ((AccessMethodFromNode)clone).AccessMethod);
        Assert.AreSame(scope, Parser.IScopedSource.GetDeclarationScope(clone));
        Assert.AreEqual(source.ReturnType, clone.ReturnType);
        Assert.AreEqual(source.Span, clone.Span);
        Assert.AreEqual(source.FullSpan, clone.FullSpan);
    }

    private sealed class InterpretationRecorder : NoOpExpressionVisitor, IScopeAwareExpressionVisitor
    {
        public InterpretFromNode? Source { get; private set; }

        public void SetScope(Scope scope) { }

        public override void Visit(InterpretFromNode node) => Source = node;
    }

    private sealed class SourceCloner : CloneQueryVisitor
    {
        public FromNode Clone(FromNode node)
        {
            node.Accept(new CloneTraverseVisitor(this));
            return (FromNode)Nodes.Pop();
        }
    }
}
