using System.Diagnostics.CodeAnalysis;

namespace Musoq.Parser.Nodes;

// The legacy constructors accept arbitrary provider types, including property types unknown at publish time.
// Keep discovery lazy and scoped to those managed nodes. The first matching public indexer wins as before.
internal static class BoundIndexer
{
    internal const string Requirement = "Bound indexer lookup requires the provider's public indexer properties.";

    [RequiresUnreferencedCode(Requirement)]
    internal static Type? Numeric(Type owner) => Find(owner, false);

    [RequiresUnreferencedCode(Requirement)]
    internal static Type? Key(Type owner) => Find(owner, true);

    [RequiresUnreferencedCode(Requirement)]
    private static Type? Find(Type owner, bool stringKey)
    {
        foreach (var property in owner.GetProperties())
        {
            if (property.GetIndexParameters() is not [{ ParameterType: var parameter }])
                continue;
            if (!stringKey || parameter == typeof(string))
                return property.PropertyType;
        }
        return null;
    }
}
