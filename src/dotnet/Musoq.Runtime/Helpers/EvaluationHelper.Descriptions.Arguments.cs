using System.Collections.Generic;
using System.Linq;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    private static readonly ResultColumns ArgumentDescriptionSchema = new(
        new Column("Overload", typeof(int), 0),
        new Column("Path", typeof(string), 1),
        new Column("Kind", typeof(string), 2),
        new Column("Type", typeof(string), 3),
        new Column("Required", typeof(bool?), 4),
        new Column("Nullable", typeof(bool), 5),
        new Column("HasDefault", typeof(bool), 6),
        new Column("Default", typeof(string), 7),
        new Column("MaxDepth", typeof(int?), 8),
        new Column("MaxNodes", typeof(int?), 9),
        new Column("MaxStringBytes", typeof(long?), 10)
    );

    /// <summary>
    /// Returns structural receiving contracts without evaluating argument
    /// expressions or opening a datasource row source. A non-null supplied
    /// list is the compile-time selected contract; null requests deterministic
    /// metadata inventory for every overload.
    /// </summary>
    public static IQueryResult<Row> GetStructuralArgumentDescriptions(
        ISchema schema,
        string methodName,
        IReadOnlyList<StructuralArgumentDescription>? selected,
        SourceExecutionContext executionContext
    )
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodName);
        ArgumentNullException.ThrowIfNull(executionContext);
        executionContext.EndWorkToken.ThrowIfCancellationRequested();

        return new QueryResult<Row>(ArgumentDescriptionSchema, () => Rows().GetEnumerator());
        IEnumerable<Row> Rows()
        {
            if (selected != null)
            {
                foreach (var row in DescribeArguments(selected, executionContext))
                    yield return row;
                yield break;
            }

            var reflectedMethods = schema.GetRawConstructors(methodName, executionContext);
            var preferredMethods = TypedSourceBindingMetadata.PreferTypedSource(schema, methodName, reflectedMethods);
            var usesTypedRegistration =
                schema is ITypedSourceSchema typedSchema
                && typedSchema.TryGetTypedSourceRegistration(methodName, out _);
            var methods = usesTypedRegistration
                ? preferredMethods.Select(static method => (Method: method, Signature: string.Empty)).ToArray()
                : preferredMethods
                    .Select(static method =>
                        (Method: method, Signature: StructuralArgumentDescriptionFactory.CanonicalSignature(method))
                    )
                    .OrderBy(static item => item.Signature, StringComparer.Ordinal)
                    .ThenBy(
                        static item =>
                            item.Method.ConstructorInfo.OriginConstructor?.DeclaringType?.AssemblyQualifiedName,
                        StringComparer.Ordinal
                    )
                    .ThenBy(static item => item.Method.ConstructorInfo.OriginConstructor?.MetadataToken ?? 0)
                    .ToArray();

            for (var overload = 0; overload < methods.Length; overload++)
            {
                executionContext.EndWorkToken.ThrowIfCancellationRequested();
                foreach (
                    var row in DescribeArguments(
                        StructuralArgumentDescriptionFactory.Create(methods[overload].Method, overload),
                        executionContext
                    )
                )
                    yield return row;
            }
        }
    }

    private static IEnumerable<Row> DescribeArguments(
        IReadOnlyList<StructuralArgumentDescription> descriptions,
        SourceExecutionContext executionContext
    )
    {
        foreach (var description in descriptions)
        {
            executionContext.EndWorkToken.ThrowIfCancellationRequested();
            yield return new DescriptionArgumentRow(description);
        }
    }
}
