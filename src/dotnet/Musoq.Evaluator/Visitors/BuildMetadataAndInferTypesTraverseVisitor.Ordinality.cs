using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes.From;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor
{
    private TableSymbol ApplyOrdinalityIfNeeded(
        BinaryFromNode sourceNode,
        string rightAlias,
        TableSymbol rightTableSymbol
    )
    {
        var withOrdinality = sourceNode switch
        {
            ApplyFromNode apply => apply.WithOrdinality,
            JoinFromNode join => join.WithOrdinality,
            _ => false,
        };
        if (!withOrdinality)
            return rightTableSymbol;

        const string ordinalityColumnName = "Ordinal";
        if (rightTableSymbol.AliasContainsColumn(rightAlias, ordinalityColumnName))
        {
            throw new QuerySyntaxException(
                $"Apply alias '{rightAlias}' already exposes an Ordinal column. Remove WITH ORDINALITY or rename the existing column.",
                sourceNode.OrdinalitySpan,
                DiagnosticCode.MQ3002_AmbiguousColumn
            );
        }

        var ordinalColumn = new SchemaColumn(
            ordinalityColumnName,
            rightTableSymbol.GetColumns(rightAlias).Length,
            typeof(int)
        );
        var updatedSymbol = rightTableSymbol.WithAdditionalColumn(rightAlias, ordinalColumn);

        Scope.ScopeSymbolTable.UpdateSymbol(rightAlias, updatedSymbol);
        if (Visitor is BuildMetadataAndInferTypesVisitor metadataVisitor)
            metadataVisitor.UpdateInferredColumnsByAlias(rightAlias, updatedSymbol.GetColumns(rightAlias));

        return updatedSymbol;
    }
}
