using System.Collections.Generic;
using System.Collections.Immutable;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record CaptureSlice(string Name, char? Separator, bool Read);

// The original regex still validates and advances the cursor. Slicing its matched region is
// equivalent to capturing only for flat, mandatory groups with unambiguous boundaries.
internal sealed record CaptureSlicePlan(ImmutableArray<CaptureSlice> Groups)
{
    internal static CaptureSlicePlan? TryCreate(
        TextFieldDefinitionNode field,
        IReadOnlyDictionary<string, InterpretationFieldDemand>? demands = null
    )
    {
        var names = new HashSet<string>(field.CaptureGroups, StringComparer.Ordinal);
        if (demands is not null)
            names.RemoveWhere(name =>
                demands.TryGetValue($"{field.Name}.{name}", out var demand)
                && demand == InterpretationFieldDemand.Discard
            );
        if (names.Count == 0)
            return new([]);
        if (field.Modifiers != TextFieldModifier.None)
            return null;

        var remaining = field.PrimaryValue.AsSpan();
        var declared = new HashSet<string>(field.CaptureGroups, StringComparer.Ordinal);
        var groups = ImmutableArray.CreateBuilder<CaptureSlice>();
        while (remaining.StartsWith("(?<", StringComparison.Ordinal))
        {
            var close = remaining.IndexOf(')');
            var endName = remaining.IndexOf('>');
            if (endName <= 3 || close <= endName + 1)
                return null;
            var name = remaining[3..endName].ToString();
            if (!declared.Remove(name))
                return null;
            var body = remaining[(endName + 1)..close];
            remaining = remaining[(close + 1)..];
            char? separator = null;
            if (!remaining.IsEmpty)
            {
                if (!TryReadSeparator(ref remaining, out var delimiter) || !Excludes(body, delimiter))
                    return null;
                separator = delimiter;
                if (!remaining.StartsWith("(?<", StringComparison.Ordinal))
                {
                    // A fixed literal suffix cannot affect the first separator.
                    // Quantifiers, assertions and alternatives still require Match.
                    while (!remaining.IsEmpty)
                        if (!TryReadSeparator(ref remaining, out _))
                            return null;
                }
            }
            else if (body is not (".*" or ".+") && !IsWordClass(body))
                return null;

            groups.Add(new(name, separator, names.Contains(name)));
        }
        return remaining.IsEmpty && declared.Count == 0 && groups.Count > 0 ? new(groups.ToImmutable()) : null;
    }

    private static bool TryReadSeparator(ref ReadOnlySpan<char> text, out char separator)
    {
        var escaped = text[0] == '\\';
        if (escaped)
            text = text[1..];
        separator = text.IsEmpty ? '\0' : text[0];
        if (!(escaped ? @"|.+*?()[]{}^$\" : " ,:;/=-!#%@~").Contains(separator))
            return false;
        text = text[1..];
        return true;
    }

    private static bool Excludes(ReadOnlySpan<char> body, char separator) =>
        IsWordClass(body)
        || body.Length == 5
            && body[0] == '['
            && body[1] == '^'
            && body[2] == separator
            && body[3] == ']'
            && body[4] is '+' or '*'
            && separator is not ('\\' or ']');

    private static bool IsWordClass(ReadOnlySpan<char> body)
    {
        if (body.Length < 3 || body[^1] is not ('+' or '*'))
            return false;
        var atom = body[..^1];
        if (atom is @"\w" or @"\d")
            return true;
        if (atom.Length < 3 || atom[0] != '[' || atom[^1] != ']')
            return false;
        var characters = atom[1..^1];
        while (!characters.IsEmpty)
        {
            if (characters.Length >= 3 && characters[..3] is "a-z" or "A-Z" or "0-9")
                characters = characters[3..];
            else if (char.IsAsciiLetterOrDigit(characters[0]) || characters[0] == '_')
                characters = characters[1..];
            else
                return false;
        }
        return true;
    }
}
