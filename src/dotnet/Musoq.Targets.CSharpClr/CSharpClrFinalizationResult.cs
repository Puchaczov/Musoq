using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;

namespace Musoq.Targets.CSharpClr;

internal sealed record CSharpClrFinalizationResult(EmitResult EmitResult, ExecutableQueryArtifact? Artifact)
    : TargetFinalizationResult(
        ExecutionTargetIds.CSharpClr,
        EmitResult.Success,
        CreateDiagnostics(EmitResult),
        Artifact
    )
{
    private static IReadOnlyList<TargetDiagnostic> CreateDiagnostics(EmitResult result)
    {
        var diagnostics = new List<TargetDiagnostic>(result.Diagnostics.Length);
        Dictionary<(SyntaxTree, int, string, string, string), int>? occurrences = null;
        foreach (var diagnostic in result.Diagnostics)
        {
            var reportWarning =
                diagnostic.Severity == DiagnosticSeverity.Warning
                && (
                    diagnostic.Id is "CS0612" or "CS0618" || diagnostic.Descriptor.CustomTags.Contains("CustomObsolete")
                );
            if (
                (reportWarning || diagnostic.Severity == DiagnosticSeverity.Error)
                && IsMirroredProjectionDiagnostic(diagnostic, ref occurrences)
            )
                continue;
            diagnostics.Add(
                new TargetDiagnostic(
                    diagnostic.Id,
                    MapSeverity(diagnostic.Severity),
                    diagnostic.ToString(),
                    CreateSourceRange(diagnostic),
                    diagnostic.Location.SourceTree?.FilePath,
                    diagnostic.Severity == DiagnosticSeverity.Error || reportWarning
                        ? CreateSafeDiagnosticSourceSnippet(diagnostic)
                        : null
                )
                {
                    // Obsolete provider APIs can be replaced by the SQL author. Most compiler
                    // warnings describe implementation details of otherwise valid generated code.
                    IsActionableWarning = reportWarning,
                }
            );
        }

        return diagnostics;
    }

    // A projection may be emitted in both StreamAsync and ComputeRows. Pair matching
    // occurrences across the methods, keeping distinct calls in either method.
    private static bool IsMirroredProjectionDiagnostic(
        Diagnostic diagnostic,
        ref Dictionary<(SyntaxTree, int, string, string, string), int>? occurrences
    )
    {
        if (diagnostic.Location.SourceTree is not { } tree)
            return false;
        var span = diagnostic.Location.SourceSpan;
        var method = tree.GetRoot().FindToken(span.Start).Parent?.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method?.Parent is not ClassDeclarationSyntax owner)
            return false;
        var name = method.Identifier.ValueText;
        var asyncProjection = name == "StreamAsync";
        if (!asyncProjection && !name.StartsWith("ComputeRows_", StringComparison.Ordinal))
            return false;

        occurrences ??= new();
        var key = (tree, owner.SpanStart, diagnostic.Id, diagnostic.GetMessage(), tree.GetText().ToString(span));
        occurrences.TryGetValue(key, out var balance);
        occurrences[key] = balance + (asyncProjection ? 1 : -1);
        return asyncProjection ? balance < 0 : balance > 0;
    }

    private static TargetDiagnosticSeverity MapSeverity(DiagnosticSeverity severity)
    {
        return severity switch
        {
            DiagnosticSeverity.Hidden => TargetDiagnosticSeverity.Hidden,
            DiagnosticSeverity.Info => TargetDiagnosticSeverity.Info,
            DiagnosticSeverity.Warning => TargetDiagnosticSeverity.Warning,
            DiagnosticSeverity.Error => TargetDiagnosticSeverity.Error,
            _ => TargetDiagnosticSeverity.Error,
        };
    }

    private static TargetSourceRange? CreateSourceRange(Diagnostic diagnostic)
    {
        if (!diagnostic.Location.IsInSource)
            return null;

        var span = diagnostic.Location.SourceSpan;
        var lineSpan = diagnostic.Location.GetLineSpan();
        return new TargetSourceRange(
            span.Start,
            span.Length,
            lineSpan.StartLinePosition.Line + 1,
            lineSpan.StartLinePosition.Character + 1,
            lineSpan.EndLinePosition.Line + 1,
            lineSpan.EndLinePosition.Character + 1
        );
    }

    private static string? CreateSafeDiagnosticSourceSnippet(Diagnostic diagnostic)
    {
        if (diagnostic.Location.SourceTree is not { } tree || !diagnostic.Location.IsInSource)
            return null;

        var sourceText = tree.GetText();
        var position = diagnostic.Location.GetLineSpan().StartLinePosition;
        var firstLine = Math.Max(0, position.Line - 1);
        var lastLine = Math.Min(sourceText.Lines.Count - 1, position.Line + 1);
        var snippetSpan = TextSpan.FromBounds(sourceText.Lines[firstLine].Start, sourceText.Lines[lastLine].End);
        var snippet = sourceText.ToString(snippetSpan).ToCharArray();

        // Generated tokens can contain values copied from SQL literals. Mask their
        // original widths so the generated range and caret still identify the call.
        foreach (var token in tree.GetRoot().DescendantTokens(snippetSpan))
        {
            if (!IsLiteralValue(token.Kind()) || token.Span.Intersection(snippetSpan) is not { } literalSpan)
                continue;

            var start = literalSpan.Start - snippetSpan.Start;
            Array.Fill(snippet, '*', start, literalSpan.Length);
        }

        var builder = new StringBuilder();
        builder.AppendLine("-- source snippet --");
        for (var index = firstLine; index <= lastLine; index++)
        {
            var span = sourceText.Lines[index].Span;
            builder.Append(index + 1);
            builder.Append(": ");
            builder.Append(snippet, span.Start - snippetSpan.Start, span.Length);
            builder.AppendLine();
        }

        builder.Append("   ");
        builder.Append(' ', Math.Min(position.Character, 120));
        builder.AppendLine("^");
        builder.Append("-- end snippet --");
        return builder.ToString();
    }

    private static bool IsLiteralValue(SyntaxKind kind) =>
        kind
            is SyntaxKind.StringLiteralToken
                or SyntaxKind.Utf8StringLiteralToken
                or SyntaxKind.SingleLineRawStringLiteralToken
                or SyntaxKind.MultiLineRawStringLiteralToken
                or SyntaxKind.Utf8SingleLineRawStringLiteralToken
                or SyntaxKind.Utf8MultiLineRawStringLiteralToken
                or SyntaxKind.CharacterLiteralToken
                or SyntaxKind.NumericLiteralToken
                or SyntaxKind.InterpolatedStringTextToken;
}
