using Musoq.Evaluator.Utils;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Parser;

internal interface IScopedSource
{
    Scope? DeclarationScope { get; }

    static Scope? GetDeclarationScope(FromNode node) => (node as IScopedSource)?.DeclarationScope;
}
