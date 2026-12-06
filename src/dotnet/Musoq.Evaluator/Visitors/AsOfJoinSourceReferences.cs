using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

internal sealed class AsOfJoinSourceReferences(FromNode left, FromNode right)
{
    private readonly HashSet<string> _leftAliases = CollectAliases(left);
    private readonly HashSet<string> _rightAliases = CollectAliases(right);

    [Flags]
    internal enum Side
    {
        None = 0,
        Left = 1,
        Right = 2,
        Both = Left | Right,
    }

    public Side GetSides(Node expression)
    {
        var aliases = ExtractExpressionAliases(expression);
        var sides = _leftAliases.Overlaps(aliases) ? Side.Left : Side.None;
        if (_rightAliases.Overlaps(aliases))
            sides |= Side.Right;
        return sides;
    }

    public bool ReferencesOnlyRightSide(Node expression)
    {
        var aliases = ExtractExpressionAliases(expression);
        return !_leftAliases.Overlaps(aliases) && aliases.All(_rightAliases.Contains);
    }

    private static HashSet<string> CollectAliases(FromNode source)
    {
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddAliases(source, aliases);
        return aliases;
    }

    private static void AddAliases(FromNode source, HashSet<string> aliases)
    {
        aliases.Add(source.Alias);

        if (source is not JoinFromNode join)
            return;

        AddAliases(join.Source, aliases);
        AddAliases(join.With, aliases);
    }

    private static HashSet<string> ExtractExpressionAliases(Node expression)
    {
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stack = new Stack<Node>();
        stack.Push(expression);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is AccessColumnNode column)
            {
                aliases.Add(column.Alias);
                continue;
            }

            if (
                current is AccessMethodNode { Method: { } method, Alias.Length: > 0 } call
                && SourceInjectionMethodFacts.FindInjectedSourceParameter(method) is not null
            )
                aliases.Add(call.Alias);

            foreach (var child in ParserNodeChildTraversal.EnumerateChildren(current))
                stack.Push(child);
        }

        return aliases;
    }
}
