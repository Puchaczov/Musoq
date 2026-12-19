using System.Collections.Generic;

namespace Musoq.Parser.Nodes.Structure;

/// <summary>Receives immediate children in declaration order. At identifies a non-node container.</summary>
internal interface IChildSink<TSelf>
    where TSelf : struct, IChildSink<TSelf>
{
    void Add(Node? child, string member);
    void AddRange(IReadOnlyList<Node?>? children, string member);
    TSelf At(string member, int index);
}

/// <summary>Describes syntactic ownership without recursing, computing paths or evaluating types.</summary>
internal readonly partial struct NodeStructure<TSink>(TSink sink)
    where TSink : struct, IChildSink<TSink>
{
    internal void Describe(Node node)
    {
        if (node is ConstantValueNode or IdentifierNode)
            return;

        VisitExpression(node);
    }
}
