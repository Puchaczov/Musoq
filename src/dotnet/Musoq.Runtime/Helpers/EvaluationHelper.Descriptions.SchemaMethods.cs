using System.Collections.Generic;
using System.Linq;
using Musoq.Plugins;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Schema.Helpers;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    private static readonly ResultColumns MethodDescriptionSchema = new(
        new Column("Method", typeof(string), 0),
        new Column("Description", typeof(string), 1),
        new Column("Category", typeof(string), 2),
        new Column("Source", typeof(string), 3)
    );

    public static IQueryResult<Row> GetSpecificSchemaDescriptions(
        ISchema schema,
        SourceExecutionContext executionContext
    )
    {
        return DescribeConstructors(() => schema.GetRawConstructors(executionContext));
    }

    public static IQueryResult<Row> GetConstructorsForSpecificMethod(
        ISchema schema,
        string methodName,
        SourceExecutionContext executionContext
    )
    {
        return DescribeConstructors(() => schema.GetRawConstructors(methodName, executionContext));
    }

    public static IQueryResult<Row> GetMethodsForSchema(ISchema schema, SourceExecutionContext executionContext)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(executionContext);
        executionContext.EndWorkToken.ThrowIfCancellationRequested();

        var libraryFunctions = schema.GetAllLibraryFunctions();

        var methodRows =
            new List<(string Signature, string Description, string Category, string Source, int SortOrder)>();

        foreach (var function in libraryFunctions)
        {
            executionContext.EndWorkToken.ThrowIfCancellationRequested();

            if (function.Visibility != FunctionVisibility.Public)
                continue;

            var methodInfo = function.Declaration;
            var signature = SqlFunctionSignature.Format(function);
            var description = GetXmlDocumentation(methodInfo);
            var category = GetMethodCategory(methodInfo);
            var source = GetMethodSource(methodInfo);
            var sortOrder = source == "Schema" ? 0 : 1;

            methodRows.Add((signature, description, category, source, sortOrder));
        }

        var sortedRows = methodRows
            .OrderBy(row => row.SortOrder)
            .ThenBy(row => row.Category)
            .ThenBy(row => row.Signature);

        return new QueryResult<Row>(MethodDescriptionSchema, () => Rows().GetEnumerator());
        IEnumerable<Row> Rows()
        {
            foreach (var row in sortedRows)
                yield return new DescriptionMethodRow(row.Signature, row.Description, row.Category, row.Source);
        }
    }
}
