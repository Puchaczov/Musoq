using System.Linq;
using Musoq.Evaluator.Utils.Symbols;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private static JoinSource AddApplyOrdinalityAccess(JoinSource source)
    {
        var alias = RowShapeLookup.ResolveSourceAlias(source.Shape);
        var ordinal = new ExecutionVariable(CreateApplyOrdinalityVariableName(alias), typeof(int));
        var shape = AddApplyOrdinalityAccess(source.Shape, ordinal);
        var shapes = source
            .Shapes.Select(current => ReferenceEquals(current, source.Shape) ? shape : current)
            .ToArray();

        return source with
        {
            Shape = shape,
            Shapes = shapes,
            OrdinalityVariable = ordinal,
        };
    }

    private static RowShape AddApplyOrdinalityAccess(RowShape shape, ExecutionVariable ordinal)
    {
        var fields = shape.Fields.ToList();
        var ordinalIndex = fields.FindIndex(field =>
            string.Equals(field.Name, ApplyOrdinalityColumn.Name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(field.QualifiedName, ApplyOrdinalityColumn.Name, StringComparison.OrdinalIgnoreCase)
        );
        if (ordinalIndex >= 0)
        {
            fields[ordinalIndex] = fields[ordinalIndex] with
            {
                AccessStrategy = new ApplyOrdinalityAccess(ordinal.Name),
            };
        }
        else
        {
            var alias = RowShapeLookup.ResolveSourceAlias(shape);
            var outputIndex = fields.Count == 0 ? 0 : fields.Max(field => field.OutputIndex) + 1;
            fields.Add(
                new FieldBinding(
                    ApplyOrdinalityColumn.Name,
                    $"{alias}.{ApplyOrdinalityColumn.Name}",
                    outputIndex,
                    typeof(int),
                    FieldNullability.Unknown,
                    new ApplyOrdinalityAccess(ordinal.Name)
                )
            );
        }

        return shape switch
        {
            SourceEntityShape source => source with { Fields = fields },
            GeneratedRowShape generated => generated with { Fields = fields },
            TableRowShape tableRow => tableRow with { Fields = fields },
            ValuesRowShape values => values with { Fields = fields },
            _ => shape,
        };
    }

    private static string CreateApplyOrdinalityVariableName(string alias)
    {
        return CreateIdentifierCandidate($"{alias}Ordinal", 0);
    }
}
