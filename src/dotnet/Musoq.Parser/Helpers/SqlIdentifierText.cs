using Musoq.Parser.Lexing;

namespace Musoq.Parser.Helpers;

/// <summary>Formats decoded identifiers for SQL rendering.</summary>
public static class SqlIdentifierText
{
    /// <summary>Formats a single identifier, using brackets when it cannot be written bare.</summary>
    public static string Format(string name) => IsBareIdentifier(name) ? name : $"[{name}]";

    internal static string FormatAlias(string name) =>
        name.AsSpan().ContainsAny('[', ']') ? $"'{name.Escape()}'" : Format(name);

    private static bool IsBareIdentifier(ReadOnlySpan<char> name)
    {
        if (
            name.IsEmpty
            || !FastCharacterClassifier.IsIdentifierStart(name, 0)
            || KeywordLookup.TryGetKeyword(name, out _)
        )
            return false;

        var index = FastCharacterClassifier.GetIdentifierCodePointLength(name, 0);
        while (index < name.Length && FastCharacterClassifier.IsIdentifierContinue(name, index))
            index += FastCharacterClassifier.GetIdentifierCodePointLength(name, index);

        return index == name.Length;
    }
}
