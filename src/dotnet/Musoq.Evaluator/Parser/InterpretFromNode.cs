using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Parser;

/// <summary>
///     Evaluator-specific InterpretFromNode that extends the parser's InterpretFromNode.
/// </summary>
public class InterpretFromNode(string alias, Node interpretCall, ApplyType applyType, Type? returnType)
    : Musoq.Parser.Nodes.From.InterpretFromNode(alias, interpretCall, applyType, returnType ?? typeof(object)),
        IScopedSource
{
    internal Musoq.Evaluator.Utils.Scope? DeclarationScope { get; init; }

    Musoq.Evaluator.Utils.Scope? IScopedSource.DeclarationScope => DeclarationScope;

    internal static InterpretFromNode Copy(Musoq.Parser.Nodes.From.InterpretFromNode node, Node call) =>
        new InterpretFromNode(node.Alias, call, node.ApplyType, node.ReturnType)
        {
            DeclarationScope = IScopedSource.GetDeclarationScope(node),
        }.CopySpansFrom(node);
}
