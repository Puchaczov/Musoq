using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Parser;

public class AccessMethodFromNode(string alias, string sourceAlias, AccessMethodNode accessMethod, Type returnType)
    : Musoq.Parser.Nodes.From.AccessMethodFromNode(alias, sourceAlias, accessMethod, returnType),
        IScopedSource
{
    internal Musoq.Evaluator.Utils.Scope? DeclarationScope { get; init; }

    Musoq.Evaluator.Utils.Scope? IScopedSource.DeclarationScope => DeclarationScope;

    internal static AccessMethodFromNode Copy(
        Musoq.Parser.Nodes.From.AccessMethodFromNode node,
        AccessMethodNode method
    ) =>
        new AccessMethodFromNode(node.Alias, node.SourceAlias, method, node.ReturnType ?? typeof(object))
        {
            DeclarationScope = IScopedSource.GetDeclarationScope(node),
        }.CopySpansFrom(node);
}
