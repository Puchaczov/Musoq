using System.Collections.Generic;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor
{
    private readonly HashSet<FieldNode> _activeSelectAliasReferences = new(ReferenceEqualityComparer.Instance);

    public override void Visit(IdentifierNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (
            Visitor is BuildMetadataAndInferTypesVisitor buildVisitor
            && buildVisitor.ResolveSelectAliasForCurrentClause(node.Name) is { } field
            && _activeSelectAliasReferences.Add(field)
        )
        {
            try
            {
                BuildMetadataAndInferTypesVisitor.CloneExpression(field.Expression).Accept(this);
            }
            finally
            {
                _activeSelectAliasReferences.Remove(field);
            }

            return;
        }

        base.Visit(node);
    }
}
