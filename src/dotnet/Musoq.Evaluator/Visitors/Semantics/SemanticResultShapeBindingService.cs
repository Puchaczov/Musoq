using System.Collections.Generic;
using System.Globalization;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal sealed class SemanticResultShapeBindingService(ResultShapeState resultShape)
{
    private readonly Dictionary<AllColumnsNode, List<FieldNode>> _starFields = new(ReferenceEqualityComparer.Instance);

    public string CreateAlias(string alias, int schemaFromKey)
    {
        return AliasGenerator.CreateAliasIfEmpty(
            alias,
            resultShape.GeneratedAliases,
            schemaFromKey.ToString(CultureInfo.InvariantCulture)
        );
    }

    public void RegisterAlias(string alias)
    {
        resultShape.GeneratedAliases.Add(alias);
    }

    public void BindStar(AllColumnsNode star, List<FieldNode> fields) => _starFields[star] = fields;

    public void AddAllColumnsFields(List<FieldNode> fields, AllColumnsNode allColumnsNode, ref int positionCounter)
    {
        if (!_starFields.Remove(allColumnsNode, out var generatedColumns))
            return;
        foreach (var column in generatedColumns)
            fields.Add(
                new FieldNode(column.Expression, positionCounter++, column.FieldName, column.HasExplicitFieldName)
            );
    }
}
