using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Nodes;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private List<FieldNode> ProcessSingleTable(
        AllColumnsNode node,
        TableSymbol tableSymbol,
        string identifier,
        Node[]? inferredReplaceExpressions
    )
    {
        var generatedColumnIdentifier = node.Alias ?? identifier;
        (ISchema Schema, ISchemaTable Table, string TableName) tuple;
        try
        {
            tuple = tableSymbol.GetTableByAlias(generatedColumnIdentifier);
        }
        catch (KeyNotFoundException)
        {
            var span = node.SpanOrEmpty();
            throw new UnknownColumnOrAliasException(generatedColumnIdentifier, "in wildcard projection", span);
        }

        var table = tuple.Table;

        var eligibleColumns = new List<ISchemaColumn>();
        foreach (var column in table.Columns)
            if (IncludesWildcardColumn(tuple.Schema, column))
                eligibleColumns.Add(column);

        var filteredColumns = node.HasModifiers
            ? ApplyStarModifiers(node, eligibleColumns, inferredReplaceExpressions)
            : null;

        var generatedColumns = CreateGeneratedColumns(generatedColumnIdentifier);

        if (filteredColumns != null)
        {
            var projectedColumns = CreateSingleTableStarProjectedColumns(generatedColumnIdentifier, filteredColumns);
            ApplyRenameSubstitution(node, projectedColumns, node.SpanOrEmpty());

            var positionCounter = 0;
            foreach (var entry in projectedColumns)
            {
                if (entry.ReplacementExpression != null)
                {
                    AddAssembly(
                        (
                            entry.ReplacementExpression.ReturnType
                            ?? throw new InvalidOperationException(
                                $"Replacement expression for '{entry.Column.ColumnName}' has no inferred return type."
                            )
                        ).Assembly
                    );
                    generatedColumns.Add(
                        new FieldNode(entry.ReplacementExpression, positionCounter++, entry.OutputName, true)
                    );
                }
                else
                {
                    AddColumnToGeneratedColumns(
                        tableSymbol,
                        entry.Column,
                        positionCounter++,
                        generatedColumnIdentifier,
                        generatedColumns,
                        entry.OutputName,
                        node.Span
                    );
                }
            }
        }
        else
        {
            var positionCounter = 0;
            foreach (var column in eligibleColumns)
                AddColumnToGeneratedColumns(
                    tableSymbol,
                    column,
                    positionCounter++,
                    generatedColumnIdentifier,
                    generatedColumns,
                    sourceSpan: node.Span
                );
        }

        UpdateUsedColumns(generatedColumnIdentifier, table);
        return generatedColumns;
    }

    private List<FieldNode> ProcessCompoundTable(
        AllColumnsNode node,
        TableSymbol tableSymbol,
        Node[]? inferredReplaceExpressions
    )
    {
        var expanded = new List<FieldNode>();
        if (!node.HasModifiers)
        {
            foreach (var tableIdentifier in tableSymbol.CompoundTables)
            {
                var tuple = tableSymbol.GetTableByAlias(tableIdentifier);
                var table = tuple.Table;

                var generatedColumns = CreateGeneratedColumns(tableIdentifier);

                var positionCounter = 0;
                foreach (var column in table.Columns)
                    if (IncludesWildcardColumn(tuple.Schema, column))
                        AddColumnToGeneratedColumns(
                            tableSymbol,
                            column,
                            positionCounter++,
                            tableIdentifier,
                            generatedColumns,
                            sourceSpan: node.Span
                        );

                UpdateUsedColumns(tableIdentifier, table);
                expanded.AddRange(generatedColumns);
            }

            return expanded;
        }

        var allEligible = new List<(string TableIdentifier, ISchemaColumn Column)>();
        foreach (var tableIdentifier in tableSymbol.CompoundTables)
        {
            var tuple = tableSymbol.GetTableByAlias(tableIdentifier);
            var table = tuple.Table;
            foreach (var column in table.Columns)
                if (IncludesWildcardColumn(tuple.Schema, column))
                    allEligible.Add((tableIdentifier, column));
        }

        var eligibleAsColumns = allEligible.Select(e => e.Column).ToList();
        var filtered = ApplyStarModifiers(node, eligibleAsColumns, inferredReplaceExpressions);
        var projected = CreateCompoundTableStarProjectedColumns(allEligible, filtered);
        ApplyRenameSubstitution(node, projected, node.SpanOrEmpty());

        foreach (var tableIdentifier in tableSymbol.CompoundTables)
        {
            var (schema, table, _) = tableSymbol.GetTableByAlias(tableIdentifier);
            var generatedColumns = CreateGeneratedColumns(tableIdentifier);

            var positionCounter = 0;
            foreach (var column in table.Columns)
            {
                if (!IncludesWildcardColumn(schema, column))
                    continue;

                var projectedEntry = projected.FirstOrDefault(e =>
                    e.TableIdentifier == tableIdentifier && e.Column == column
                );
                if (projectedEntry == null)
                    continue;

                if (projectedEntry.ReplacementExpression != null)
                {
                    AddAssembly((projectedEntry.ReplacementExpression.ReturnType ?? typeof(object)).Assembly);
                    generatedColumns.Add(
                        new FieldNode(
                            projectedEntry.ReplacementExpression,
                            positionCounter++,
                            projectedEntry.OutputName,
                            true
                        )
                    );
                }
                else
                {
                    AddColumnToGeneratedColumns(
                        tableSymbol,
                        column,
                        positionCounter++,
                        tableIdentifier,
                        generatedColumns,
                        projectedEntry.OutputName,
                        node.Span
                    );
                }
            }

            UpdateUsedColumns(tableIdentifier, table);
            expanded.AddRange(generatedColumns);
        }
        return expanded;
    }

    private static bool IncludesWildcardColumn(ISchema schema, ISchemaColumn column) =>
        schema is TransitionSchema { HasExplicitProjection: true }
        || BuildMetadataAndInferTypesVisitorUtilities.ShouldIncludeColumnInStarExpansion(column.ColumnType);

    private static int FindOriginalIndex(
        List<(string TableIdentifier, ISchemaColumn Column)> allEligible,
        ISchemaColumn column
    )
    {
        for (var i = 0; i < allEligible.Count; i++)
            if (allEligible[i].Column == column)
                return i;

        return -1;
    }
}
