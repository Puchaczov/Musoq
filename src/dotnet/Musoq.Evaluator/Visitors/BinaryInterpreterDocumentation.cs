using System.Text;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

internal static class BinaryInterpreterDocumentation
{
    internal static void Append(StringBuilder builder, BinarySchemaNode schema, string[] typeParameters)
    {
        builder.AppendLine("/// <summary>");
        builder.AppendLine(
            System.Globalization.CultureInfo.InvariantCulture,
            $"/// Generated interpreter for binary schema '{schema.Name}'."
        );
        if (schema.IsGeneric)
            builder.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"/// This is a generic schema with type parameters: {string.Join(", ", typeParameters)}."
            );
        if (!string.IsNullOrEmpty(schema.Extends))
            builder.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"/// Extends schema '{schema.Extends}'."
            );
        builder.AppendLine("/// </summary>");
    }
}
