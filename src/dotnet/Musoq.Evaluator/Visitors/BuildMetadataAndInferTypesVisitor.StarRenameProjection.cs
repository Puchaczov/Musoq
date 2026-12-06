using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private static List<StarProjectedColumn> CreateSingleTableStarProjectedColumns(
        string generatedColumnIdentifier,
        List<(ISchemaColumn Column, Node? ReplacementExpression)> filteredColumns
    )
    {
        return filteredColumns
            .Select(entry => new StarProjectedColumn(
                generatedColumnIdentifier,
                entry.Column,
                entry.ReplacementExpression,
                entry.Column.ColumnName
            ))
            .ToList();
    }

    private static List<StarProjectedColumn> CreateCompoundTableStarProjectedColumns(
        List<(string TableIdentifier, ISchemaColumn Column)> allEligible,
        List<(ISchemaColumn Column, Node? ReplacementExpression)> filtered
    )
    {
        var projected = new List<StarProjectedColumn>(filtered.Count);
        foreach (var entry in filtered)
        {
            var originalIndex = FindOriginalIndex(allEligible, entry.Column);
            var tableIdentifier = allEligible[originalIndex].TableIdentifier;
            projected.Add(
                new StarProjectedColumn(
                    tableIdentifier,
                    entry.Column,
                    entry.ReplacementExpression,
                    entry.Column.ColumnName
                )
            );
        }

        return projected;
    }

    private static void ApplyRenameSubstitution(
        AllColumnsNode node,
        List<StarProjectedColumn> projectedColumns,
        TextSpan span
    )
    {
        if (node.RenameItems is not { Length: > 0 })
            return;

        var renamedIndexes = new Dictionary<int, string>();

        foreach (var rename in node.RenameItems)
        {
            var sourceIndex = FindRenameSourceIndex(projectedColumns, rename.SourceName);
            var sourceSpan = rename.SourceSpan ?? span;
            if (sourceIndex == AmbiguousRenameSource)
                throw new StarModifierValidationException(
                    $"RENAME source column '{rename.SourceName}' matches more than one output column. Qualify it with its source alias.",
                    DiagnosticCode.MQ3002_AmbiguousColumn,
                    sourceSpan
                );

            if (sourceIndex == MissingRenameSource)
                throw new StarModifierValidationException(
                    $"RENAME references non-existent output column '{rename.SourceName}'.",
                    DiagnosticCode.MQ3070_StarRenameColumnNotFound,
                    sourceSpan
                );

            if (!renamedIndexes.TryAdd(sourceIndex, rename.TargetName))
                throw new StarModifierValidationException(
                    $"Duplicate source column '{rename.SourceName}' in RENAME list.",
                    DiagnosticCode.MQ3068_StarRenameDuplicateSource,
                    sourceSpan
                );
        }

        ApplyRenameTargets(projectedColumns, renamedIndexes, span);
    }

    private static void ApplyRenameTargets(
        List<StarProjectedColumn> projectedColumns,
        Dictionary<int, string> renamedIndexes,
        TextSpan span
    )
    {
        var finalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targetNames = new HashSet<string>(renamedIndexes.Values, StringComparer.OrdinalIgnoreCase);
        var isSingleTableExpansion =
            projectedColumns
                .Select(static column => column.TableIdentifier)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() == 1;

        for (var i = 0; i < projectedColumns.Count; i++)
        {
            var finalName =
                renamedIndexes.TryGetValue(i, out var renamed) ? renamed
                : isSingleTableExpansion ? projectedColumns[i].Column.ColumnName
                : projectedColumns[i].OutputName;

            if (!finalNames.Add(finalName) && targetNames.Contains(finalName))
                throw new StarModifierValidationException(
                    $"RENAME would produce duplicate output column '{finalName}'.",
                    DiagnosticCode.MQ3069_StarRenameDuplicateTarget,
                    span
                );
        }

        foreach (var (index, targetName) in renamedIndexes)
            projectedColumns[index].OutputName = targetName;
    }

    private const int MissingRenameSource = -1;
    private const int AmbiguousRenameSource = -2;

    private static int FindRenameSourceIndex(List<StarProjectedColumn> projectedColumns, string sourceName)
    {
        var exactIndex = FindRenameSourceIndex(projectedColumns, sourceName, static column => column.OutputName);
        if (exactIndex != MissingRenameSource)
            return exactIndex;

        var qualifiedIndex = FindRenameSourceIndex(
            projectedColumns,
            sourceName,
            static column => $"{column.TableIdentifier}.{column.Column.ColumnName}"
        );
        if (qualifiedIndex != MissingRenameSource)
            return qualifiedIndex;

        return FindRenameSourceIndex(projectedColumns, sourceName, static column => column.Column.ColumnName);
    }

    private static int FindRenameSourceIndex(
        List<StarProjectedColumn> projectedColumns,
        string sourceName,
        Func<StarProjectedColumn, string> nameSelector
    )
    {
        var matchIndex = MissingRenameSource;
        for (var i = 0; i < projectedColumns.Count; i++)
        {
            if (!string.Equals(nameSelector(projectedColumns[i]), sourceName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (matchIndex != MissingRenameSource)
                return AmbiguousRenameSource;

            matchIndex = i;
        }

        return matchIndex;
    }

    private sealed class StarProjectedColumn(
        string tableIdentifier,
        ISchemaColumn column,
        Node? replacementExpression,
        string outputName
    )
    {
        public string TableIdentifier { get; } = tableIdentifier;

        public ISchemaColumn Column { get; } = column;

        public Node? ReplacementExpression { get; } = replacementExpression;

        public string OutputName { get; set; } = outputName;
    }
}
