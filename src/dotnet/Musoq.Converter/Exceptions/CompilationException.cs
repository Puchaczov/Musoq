using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Musoq.Converter.Exceptions;

public class CompilationException : Exception
{
    public CompilationException(string message, Exception innerException)
        : base(message, innerException) { }

    public CompilationException(string message)
        : base(message) { }

    public CompilationException() { }

    internal CompilationException(string message, IReadOnlyList<TargetDiagnostic> targetDiagnostics)
        : base(message) => TargetDiagnostics = targetDiagnostics;

    internal IReadOnlyList<TargetDiagnostic> TargetDiagnostics { get; } = [];

    internal static CompilationException FromFinalization(
        TargetFinalizationResult result,
        CancellationToken cancellationToken,
        bool includeSourceSnippets = false
    )
    {
        var message = new StringBuilder();
        foreach (var diagnostic in result.Diagnostics)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (diagnostic.Severity != TargetDiagnosticSeverity.Error)
                continue;

            message.AppendLine(diagnostic.Message);
            if (includeSourceSnippets && !string.IsNullOrWhiteSpace(diagnostic.SourceSnippet))
                message.AppendLine(diagnostic.SourceSnippet);
        }

        return new CompilationException(message.ToString(), result.Diagnostics);
    }
}
