using System.Collections.Generic;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class SubqueryToCteRewriteVisitor
{
    private static CteInnerExpressionNode[] FlattenNestedCteDefinitions(CteInnerExpressionNode[] sets)
    {
        var flattened = new List<CteInnerExpressionNode>(sets.Length);

        foreach (var set in sets)
        {
            if (set.Value is CteExpressionNode nested)
            {
                flattened.AddRange(nested.InnerExpression);
                flattened.Add(StructuralNodeRebuildSupport.RebuildCte(set, nested.OuterExpression));
            }
            else
                flattened.Add(set);
        }

        return flattened.ToArray();
    }
}
