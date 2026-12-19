using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Musoq.Parser.Compatibility;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.Structure;

namespace Musoq.Parser.Traversal;

internal static class AstChildren
{
    internal static IReadOnlyList<AstChild> Of(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var children = new List<AstChild>();
        Describe(node, new PathCollector(children));
        return children;
    }

    internal static void Walk(Node node, AstWalker walker) => Describe(node, new WalkerSink(walker));

    private static void Describe<TSink>(Node node, TSink sink)
        where TSink : struct, IChildSink<TSink>
    {
        if (
            RuntimeFeature.IsDynamicCodeSupported
            && SupportsExternalMembers
            && node.GetType().Assembly != typeof(Node).Assembly
        )
        {
#pragma warning disable IL2026 // Roslyn cannot see the embedded linker substitution. ILLink still verifies reachability.
            new ExternalNodeMembers<TSink>(sink).Describe(node);
#pragma warning restore IL2026
        }
        new NodeStructure<TSink>(sink).Describe(node);
    }

    // ILLink.Substitutions.xml disables discovery for trimmed consumers, including managed ones.
    private static bool SupportsExternalMembers => true;

    private readonly struct WalkerSink(AstWalker walker) : IChildSink<WalkerSink>
    {
        public void Add(Node? child, string member) => walker.Walk(child);

        public void AddRange(IReadOnlyList<Node?>? children, string member)
        {
            if (children is null)
                return;
            for (var index = 0; index < children.Count; index++)
                walker.Walk(children[index]);
        }

        public WalkerSink At(string member, int index) => this;
    }

    private readonly struct PathCollector(List<AstChild> children, string? prefix = null) : IChildSink<PathCollector>
    {
        public void Add(Node? child, string member)
        {
            if (child is not null)
                children.Add(new AstChild(prefix is null ? member : prefix + member, child));
        }

        public void AddRange(IReadOnlyList<Node?>? items, string member)
        {
            if (items is null)
                return;
            for (var index = 0; index < items.Count; index++)
                Add(items[index], $"{member}[{index}]");
        }

        public PathCollector At(string member, int index) => new(children, $"{prefix}{member}[{index}].");
    }
}
