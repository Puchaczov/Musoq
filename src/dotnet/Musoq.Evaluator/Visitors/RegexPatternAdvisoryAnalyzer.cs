using System.Collections.Generic;
using System.Linq;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Plugins;

namespace Musoq.Evaluator.Visitors;

internal static class RegexPatternAdvisoryAnalyzer
{
    private static readonly Dictionary<string, (int Index, int MinimumArity, int MaximumArity)> PatternArguments = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Match"] = (0, 2, 2),
        ["RegexMatches"] = (0, 2, 2),
        ["RegexReplace"] = (1, 3, 3),
        ["RegexExtract"] = (1, 2, 3),
        ["RegexExtractAll"] = (1, 2, 3),
        ["IsMatch"] = (1, 2, 2),
    };

    internal static IReadOnlyList<Diagnostic> FilterSyntaxDiagnostics(
        RootNode query,
        SourceText sourceText,
        IEnumerable<Diagnostic> diagnostics
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(sourceText);
        ArgumentNullException.ThrowIfNull(diagnostics);

        var suppressedSpans = new HashSet<(int Start, int End)>();
        var literals = new LiteralOriginResolver(query, sourceText);
        CollectRegexPatterns(
            query,
            literals,
            suppressedSpans,
            new HashSet<Node>(ReferenceEqualityComparer.Instance),
            static method => FindPatternArgument(method, method.Name)
        );

        return diagnostics
            .Where(diagnostic =>
                diagnostic.Code != DiagnosticCode.MQ5014_SuspiciousOrdinaryStringEscape
                || !suppressedSpans.Contains((diagnostic.Span.Start, diagnostic.Span.End))
            )
            .ToArray();
    }

    internal static void SuppressLexicalDiagnostics(
        RootNode query,
        SourceText sourceText,
        DiagnosticContext diagnostics
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(sourceText);
        ArgumentNullException.ThrowIfNull(diagnostics);

        var suppressedSpans = new HashSet<(int Start, int End)>();
        CollectRegexPatterns(
            query,
            new LiteralOriginResolver(query, sourceText),
            suppressedSpans,
            new HashSet<Node>(ReferenceEqualityComparer.Instance),
            GetBoundRegexPattern
        );

        diagnostics.SuppressDiagnostics(diagnostic =>
            diagnostic.Code == DiagnosticCode.MQ5014_SuspiciousOrdinaryStringEscape
            && suppressedSpans.Contains((diagnostic.Span.Start, diagnostic.Span.End))
        );
    }

    public static void Analyze(SemanticAdvisoryContext context)
    {
        if (context.Diagnostics.SourceText is { } sourceText)
            SuppressLexicalDiagnostics(context.Query, sourceText, context.Diagnostics);

        Visit(context, context.Query, new HashSet<Node>(ReferenceEqualityComparer.Instance));
    }

    private static void Visit(SemanticAdvisoryContext context, Node node, HashSet<Node> visited)
    {
        if (!visited.Add(node))
            return;

        switch (node)
        {
            case RLikeNode rLike:
                ReportIfHazardous(context, rLike.Right);
                break;
            case AccessMethodNode method when GetBoundRegexPattern(method) is { } pattern:
                ReportIfHazardous(context, pattern);
                break;
        }

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            Visit(context, child, visited);
    }

    private static Node? GetBoundRegexPattern(AccessMethodNode method)
    {
        return method.Method is { } boundMethod && boundMethod.DeclaringType == typeof(LibraryBase)
            ? FindPatternArgument(method, boundMethod.Name)
            : null;
    }

    private static Node? FindPatternArgument(AccessMethodNode method, string name)
    {
        var arguments = method.Arguments.Args;
        if (
            !PatternArguments.TryGetValue(name, out var pattern)
            || arguments.Length < pattern.MinimumArity
            || arguments.Length > pattern.MaximumArity
        )
            return null;

        return arguments[pattern.Index];
    }

    private static void ReportIfHazardous(SemanticAdvisoryContext context, Node pattern)
    {
        if (!context.Literals.TryResolve(pattern, out var origin) || origin.IsRaw)
        {
            return;
        }

        if (!TryFindWordBoundary(origin, out var span))
            return;

        context.Report(
            DiagnosticCode.MQ5015_SuspiciousRegexEscape,
            ErrorCatalog.GetMessage(DiagnosticCode.MQ5015_SuspiciousRegexEscape, "\\b"),
            span
        );
    }

    private static bool TryFindWordBoundary(LiteralOrigin origin, out TextSpan span)
    {
        span = default;
        var pattern = origin.Value.AsSpan();
        if (!pattern.Contains('\b'))
            return false;

        var sourceIndex = 0;
        var escaped = false;
        var classDepth = 0;
        var classStart = -1;
        var subtraction = false;
        for (var index = 0; index < pattern.Length; index++)
        {
            var character = pattern[index];
            if (character == '\b')
            {
                var authoredOffset = ReadBackspaceOrigin(origin.Content, ref sourceIndex);
                if (classDepth == 0 && authoredOffset is { } offset)
                {
                    span = origin.ContentSpan(offset, 2);
                    return true;
                }
            }

            if (escaped)
            {
                escaped = false;
                subtraction = false;
                continue;
            }

            if (character == '[' && (classDepth == 0 || subtraction))
            {
                classStart = index;
                classDepth++;
            }
            else if (character == ']' && classDepth > 0 && CanCloseCharacterClass(pattern, classStart, index))
            {
                classDepth--;
                classStart = -1;
            }

            escaped = character == '\\';
            subtraction = character == '-' && classDepth > 0 && index > classStart + 1;
        }

        return false;
    }

    private static bool CanCloseCharacterClass(ReadOnlySpan<char> pattern, int classStart, int index) =>
        classStart < 0 || index > classStart + 1 && (index != classStart + 2 || pattern[classStart + 1] != '^');

    private static int? ReadBackspaceOrigin(ReadOnlySpan<char> source, ref int index)
    {
        while (index < source.Length)
        {
            var start = index++;
            if (source[start] == '\b')
                return null;
            if (source[start] != '\\' || index >= source.Length)
                continue;

            var escape = source[index++];
            if (escape == 'b')
                return start;
            if (escape == '\b')
                return null;

            var hex = escape switch
            {
                'x' => "08",
                'u' => "0008",
                _ => null,
            };
            if (hex != null && source[index..].StartsWith(hex, StringComparison.Ordinal))
            {
                index += hex.Length;
                return null;
            }
        }

        return null;
    }

    private static void CollectRegexPatterns(
        Node node,
        LiteralOriginResolver literals,
        HashSet<(int Start, int End)> suppressedSpans,
        HashSet<Node> visited,
        Func<AccessMethodNode, Node?> resolvePattern
    )
    {
        if (!visited.Add(node))
            return;

        switch (node)
        {
            case RLikeNode rLike:
                AddSuppressibleSpan(literals, rLike.Right, suppressedSpans);
                break;
            case AccessMethodNode method when resolvePattern(method) is { } pattern:
                AddSuppressibleSpan(literals, pattern, suppressedSpans);
                break;
        }

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            CollectRegexPatterns(child, literals, suppressedSpans, visited, resolvePattern);
    }

    private static void AddSuppressibleSpan(
        LiteralOriginResolver literals,
        Node pattern,
        HashSet<(int Start, int End)> suppressedSpans
    )
    {
        if (
            literals.TryResolve(pattern, out var origin)
            && !origin.IsRaw
            && origin.Content.Contains("\\b", StringComparison.Ordinal)
            && StringEscapeRiskDetector.Find(origin.Content, origin.ContentStart) is { } risk
        )
        {
            suppressedSpans.Add((risk.Span.Start, risk.Span.End));
        }
    }
}
