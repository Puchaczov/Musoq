using System.Text;

namespace Musoq.Schema.Interpreters;

internal static partial class TextPatternCompiler
{
    internal static string ApplyGreediness(string pattern, bool greedy, bool lazy)
    {
        if (!greedy && !lazy)
            return pattern;

        var builder = new StringBuilder(pattern.Length + 8);
        for (var i = 0; i < pattern.Length; i++)
        {
            var current = pattern[i];
            if (current == '\\')
            {
                AppendEscape(builder, pattern, ref i);
                continue;
            }

            if (current == '[')
            {
                AppendCharacterClass(builder, pattern, ref i);
                continue;
            }

            if (current == '(' && i + 1 < pattern.Length && pattern[i + 1] == '?')
            {
                if (TryAppendComment(builder, pattern, ref i))
                    continue;

                builder.Append("(?");
                i++;
                continue;
            }

            if (current is '*' or '+' or '?')
            {
                builder.Append(current);
                AppendQuantifierMode(builder, pattern, ref i, greedy, lazy);
                continue;
            }

            if (current == '{' && IsQuantifier(pattern, i, out var end))
            {
                builder.Append(pattern.AsSpan(i, end - i + 1));
                i = end;
                AppendQuantifierMode(builder, pattern, ref i, greedy, lazy);
                continue;
            }

            builder.Append(current);
        }

        return builder.ToString();
    }

    private static void AppendCharacterClass(StringBuilder builder, string pattern, ref int index)
    {
        var depth = 1;
        var firstMember = AppendCharacterClassPrefix(builder, pattern, ref index);
        while (index + 1 < pattern.Length)
        {
            var current = pattern[++index];
            if (current == '\\')
            {
                AppendEscape(builder, pattern, ref index);
                continue;
            }

            builder.Append(current);
            if (current == ']')
            {
                depth--;
                if (depth == 0)
                    return;
                continue;
            }
            if (current != '-' || index == firstMember || index + 1 >= pattern.Length || pattern[index + 1] != '[')
                continue;

            depth++;
            index++;
            firstMember = AppendCharacterClassPrefix(builder, pattern, ref index);
        }
    }

    private static void AppendEscape(StringBuilder builder, string pattern, ref int index)
    {
        builder.Append('\\');
        if (index + 1 == pattern.Length)
            return;

        var escape = pattern[++index];
        builder.Append(escape);
        // A control escape can consume a bracket or another backslash.
        if (escape == 'c' && index + 1 < pattern.Length)
            builder.Append(pattern[++index]);
    }

    private static int AppendCharacterClassPrefix(StringBuilder builder, string pattern, ref int index)
    {
        builder.Append('[');
        if (index + 1 < pattern.Length && pattern[index + 1] == '^')
            builder.Append(pattern[++index]);
        var firstMember = index + 1;
        if (firstMember < pattern.Length && pattern[firstMember] == ']')
            builder.Append(pattern[++index]);
        return firstMember;
    }

    private static void AppendQuantifierMode(
        StringBuilder builder,
        string pattern,
        ref int index,
        bool greedy,
        bool lazy
    )
    {
        var next = index + 1;
        while (next < pattern.Length && TryAppendComment(builder, pattern, ref next))
            index = next++;

        var hasLazyMarker = index + 1 < pattern.Length && pattern[index + 1] == '?';
        if (hasLazyMarker)
        {
            if (!greedy)
                builder.Append('?');
            index++;
        }
        else if (lazy)
        {
            builder.Append('?');
        }
    }

    private static bool TryAppendComment(StringBuilder builder, string pattern, ref int index)
    {
        if (!pattern.AsSpan(index).StartsWith("(?#", StringComparison.Ordinal))
            return false;

        var end = pattern.IndexOf(')', index + 3);
        if (end < 0)
            return false;

        builder.Append(pattern.AsSpan(index, end - index + 1));
        index = end;
        return true;
    }

    private static bool IsQuantifier(string pattern, int start, out int end)
    {
        end = start + 1;
        var digitsBeforeComma = 0;
        while (end < pattern.Length && char.IsDigit(pattern[end]))
        {
            digitsBeforeComma++;
            end++;
        }

        if (digitsBeforeComma == 0)
            return false;

        if (end < pattern.Length && pattern[end] == ',')
        {
            end++;
            while (end < pattern.Length && char.IsDigit(pattern[end]))
                end++;
        }

        if (end >= pattern.Length || pattern[end] != '}')
            return false;

        return true;
    }
}
