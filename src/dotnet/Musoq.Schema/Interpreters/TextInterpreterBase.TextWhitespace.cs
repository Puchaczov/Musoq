using System.Buffers;

namespace Musoq.Schema.Interpreters;

public abstract partial class TextInterpreterBase<TOut>
{
    private static readonly char[] TextWhitespaceCharacters = [' ', '\t', '\r', '\n'];

    private static readonly SearchValues<char> Whitespace = SearchValues.Create(TextWhitespaceCharacters);

    private static int WhitespaceLength(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty || !IsTextWhitespace(text[0]))
            return 0;
        if (text.Length == 1 || !IsTextWhitespace(text[1]))
            return 1;

        var end = text[2..].IndexOfAnyExcept(Whitespace);
        return end < 0 ? text.Length : end + 2;
    }

    private static bool IsTextWhitespace(char value)
    {
        return value is ' ' or '\t' or '\r' or '\n';
    }

    protected ParseAttempt<string> ReadWhitespaceStatus(
        ReadOnlySpan<char> text,
        string quantifier = "+",
        bool trim = false,
        bool ltrim = false,
        bool rtrim = false,
        bool lower = false,
        bool upper = false,
        string? fieldName = null
    )
    {
        if (CheckTextPositionStatus(text, fieldName) is { } failure)
            return ParseAttempt<string>.Failed(default, failure);
        var start = ParsePosition;

        if (quantifier is not ("+" or "*" or "?"))
            return FailText<string>(
                ParseErrorCode.GeneralError,
                fieldName,
                $"Unknown whitespace quantifier '{quantifier}'"
            );

        var remaining = text[start..];
        ParsePosition += WhitespaceLength(quantifier == "?" && !remaining.IsEmpty ? remaining[..1] : remaining);

        if (quantifier == "+" && ParsePosition == start)
            return FailText<string>(ParseErrorCode.ExpectedWhitespace, fieldName, "Expected whitespace");

        var value = text.Slice(start, ParsePosition - start).ToString();
        return ParseAttempt<string>.Success(ApplyModifiers(value, ltrim || trim, rtrim || trim, lower, upper));
    }
}
