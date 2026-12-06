using System.Collections.Generic;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal sealed class NamedWindowDefinitionValidator
{
    private readonly Stack<Dictionary<string, WindowSpecificationNode>?> _scopes = new();

    internal void Precollect(WindowNode? window, Action<DiagnosticCode, string, TextSpan> report)
    {
        if (window == null)
        {
            _scopes.Push(null);
            return;
        }

        var definitions = new Dictionary<string, WindowSpecificationNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in window.Definitions)
        {
            if (definitions.TryAdd(definition.Name, definition.Specification))
                continue;

            report(
                DiagnosticCode.MQ3105_DuplicateNamedWindow,
                $"Window definition '{definition.Name}' is declared more than once in this query.",
                definition.SpanOrEmpty()
            );
        }

        _scopes.Push(definitions);
    }

    internal void EndScope()
    {
        if (_scopes.Count > 0)
            _scopes.Pop();
    }

    internal WindowSpecificationNode? Resolve(WindowFunctionNode node, Action<DiagnosticCode, string, TextSpan> report)
    {
        if (!node.IsNamedWindowReference || node.WindowName is not { } windowName)
            return null;

        if (
            _scopes.TryPeek(out var definitions)
            && definitions != null
            && definitions.TryGetValue(windowName, out var spec)
        )
            return spec;

        report(
            DiagnosticCode.MQ3104_UnknownNamedWindow,
            $"Named window '{windowName}' is not defined in the current query.",
            node.SpanOrEmpty()
        );
        return null;
    }
}
