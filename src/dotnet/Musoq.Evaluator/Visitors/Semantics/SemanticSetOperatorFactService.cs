using System.Linq;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal sealed class SemanticSetOperatorFactService
{
    public int[] CreatePositionIndexes(QueryNode node, string[] keys)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(keys);

        if (keys.Length == 0)
            return Enumerable.Range(0, node.Select.Fields.Length).ToArray();

        var indexes = new int[keys.Length];

        for (var i = 0; i < keys.Length; i++)
            indexes[i] = TryGetFieldPosition(node, keys[i], out var position) ? position : 0;

        return indexes;
    }

    public Type[] CreatePositionTypes(QueryNode node, string[] keys)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(keys);

        if (keys.Length == 0)
            return node.Select.Fields.Select(static field => field.ReturnType ?? typeof(object)).ToArray();

        var types = new Type[keys.Length];

        for (var i = 0; i < keys.Length; i++)
        {
            if (TryGetFieldPosition(node, keys[i], out var position))
                types[i] = node.Select.Fields[position].ReturnType ?? typeof(object);
            else
                types[i] = typeof(object);
        }

        return types;
    }

    public bool TryGetFieldPosition(QueryNode node, string key, out int position)
    {
        var match = FindField(node, key);
        position = match.IsUnique ? match.FirstPosition : 0;
        return match.IsUnique;
    }

    public SetOperationKeyMatch FindField(QueryNode node, string key)
    {
        ArgumentNullException.ThrowIfNull(node);
        var fields = node.Select.Fields;
        var labels = FindMatches(
            fields,
            key,
            static (field, name) => string.Equals(field.FieldName, name, StringComparison.OrdinalIgnoreCase)
        );
        return labels.IsMissing ? FindMatches(fields, key, MatchesKey) : labels;
    }

    private static SetOperationKeyMatch FindMatches(
        FieldNode[] fields,
        string key,
        Func<FieldNode, string, bool> matches
    )
    {
        var firstPosition = -1;
        for (var index = 0; index < fields.Length; index++)
        {
            if (!matches(fields[index], key))
                continue;

            if (firstPosition >= 0)
                return new SetOperationKeyMatch(firstPosition, index);

            firstPosition = index;
        }

        return new SetOperationKeyMatch(firstPosition, -1);
    }

    private static bool MatchesKey(FieldNode field, string key)
    {
        if (
            !string.IsNullOrWhiteSpace(field.FieldName)
            && field.FieldName.EndsWith($".{key}", StringComparison.OrdinalIgnoreCase)
        )
        {
            return true;
        }

        var expressionText = field.Expression.ToString();

        if (string.Equals(expressionText, key, StringComparison.OrdinalIgnoreCase))
            return true;

        return expressionText.EndsWith($".{key}", StringComparison.OrdinalIgnoreCase);
    }
}

internal readonly record struct SetOperationKeyMatch(int FirstPosition, int SecondPosition)
{
    public bool IsMissing => FirstPosition < 0;

    public bool IsAmbiguous => SecondPosition >= 0;

    public bool IsUnique => !IsMissing && !IsAmbiguous;
}
