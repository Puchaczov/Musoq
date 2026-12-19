using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.Structure;

namespace Musoq.Parser.Compatibility;

internal readonly struct ExternalNodeMembers<TSink>(TSink sink)
    where TSink : struct, IChildSink<TSink>
{
    private const string ExternalMetadata =
        "Automatic traversal of external Node subclasses requires their public members.";

    // Untrimmed extensions have no shared child interface. Preserve the legacy member order only
    // for additional members defined outside Parser. Inherited syntax uses the typed traversal.
    [RequiresUnreferencedCode(ExternalMetadata)]
    internal void Describe(Node node)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
        var type = node.GetType();
        foreach (var property in type.GetProperties(flags).OrderBy(static property => property.MetadataToken))
        {
            if (
                property.DeclaringType?.Assembly == typeof(Node).Assembly
                || !property.CanRead
                || property.GetIndexParameters().Length != 0
                || !CanContainChildren(property.PropertyType)
            )
                continue;
            AddExternalValue(property.GetValue(node), property.Name);
        }
        foreach (var field in type.GetFields(flags).OrderBy(static field => field.MetadataToken))
            if (field.DeclaringType?.Assembly != typeof(Node).Assembly)
                AddExternalValue(field.GetValue(node), field.Name);
    }

    private static bool CanContainChildren(Type type) =>
        type != typeof(string)
        && (
            typeof(Node).IsAssignableFrom(type)
            || typeof(IEnumerable).IsAssignableFrom(type)
            || typeof(ITuple).IsAssignableFrom(type)
            || type == typeof(object)
            || type.Namespace?.StartsWith("Musoq.Parser.Nodes", StringComparison.Ordinal) == true
        );

    [RequiresUnreferencedCode(ExternalMetadata)]
    private void AddExternalValue(object? value, string path)
    {
        switch (value)
        {
            case null or string or Type:
                return;
            case Node node:
                sink.Add(node, path);
                return;
            case IEnumerable items:
                var index = 0;
                foreach (var item in items)
                    AddExternalValue(item, $"{path}[{index++}]");
                return;
            case ITuple tuple:
                for (var i = 0; i < tuple.Length; i++)
                    AddExternalValue(tuple[i], $"{path}.Item{i + 1}");
                return;
        }

        var type = value.GetType();
        if (type.Namespace?.StartsWith("Musoq.Parser.Nodes", StringComparison.Ordinal) != true)
            return;
        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            if (
                property.CanRead
                && property.GetIndexParameters().Length == 0
                && CanContainChildren(property.PropertyType)
            )
                AddExternalValue(property.GetValue(value), $"{path}.{property.Name}");
    }
}
