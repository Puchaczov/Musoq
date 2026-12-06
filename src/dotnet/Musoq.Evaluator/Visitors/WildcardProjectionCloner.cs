using System.Collections.Generic;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static class WildcardProjectionCloner
{
    internal static AllColumnsNode Clone(AllColumnsNode node, Stack<Node> nodes)
    {
        ArgumentNullException.ThrowIfNull(node);
        var replacements = node.ReplaceItems;
        if (node.ReplaceItems is { Length: > 0 } items)
        {
            replacements = new StarReplaceItemNode[items.Length];
            for (var index = replacements.Length - 1; index >= 0; index--)
                replacements[index] = new StarReplaceItemNode(nodes.Pop(), items[index].ColumnName);
        }

        return new AllColumnsNode(
            node.Alias,
            node.LikePattern,
            node.IsNotLike,
            node.ExcludeColumns,
            replacements,
            node.RenameItems
        )
        {
            LikePatternSpan = node.LikePatternSpan,
        }.CopySpansFrom(node);
    }
}
