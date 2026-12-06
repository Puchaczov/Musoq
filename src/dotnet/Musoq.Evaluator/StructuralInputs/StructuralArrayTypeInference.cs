using System.Collections.Generic;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator;

internal static class StructuralArrayTypeInference
{
    internal static Type ElementType(IReadOnlyList<Node> elements)
    {
        Type? sharedType = null;
        var nullable = false;
        foreach (var element in elements)
        {
            if (element.ReturnType is not { } type)
                continue;
            if (type is NullNode.NullType || type == typeof(DBNull))
            {
                nullable = true;
                continue;
            }
            var underlying = Nullable.GetUnderlyingType(type);
            nullable |= underlying != null;
            var scalar = underlying ?? type;
            if (sharedType != null && sharedType != scalar)
                return typeof(object);
            sharedType = scalar;
        }
        return nullable && sharedType != null
            ? PrimitiveTypeResolver.MakeNullable(sharedType)
            : sharedType ?? typeof(object);
    }
}
