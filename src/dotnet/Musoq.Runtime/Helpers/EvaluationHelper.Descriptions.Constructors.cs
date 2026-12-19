using System.Collections.Generic;
using System.Linq;
using Musoq.Runtime.Tables;
using Musoq.Schema.Reflection;
using Musoq.Schema.StructuralInputs;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    private static IQueryResult<Row> DescribeConstructors(Func<SchemaMethodInfo[]> getConstructors)
    {
        var constructors = getConstructors();
        var width = constructors.Length == 0 ? 1 : 1 + constructors.Max(item => item.ConstructorInfo.Arguments.Length);
        var columns = new Column[width];
        columns[0] = new Column("Name", typeof(string), 0);

        for (var i = 1; i < columns.Length; i++)
            columns[i] = new Column($"Param {i - 1}", typeof(string), i);

        var layout = RowLayout.Create(
            columns.Length,
            columns.Select(static column => new RowLayoutName(column.ColumnName, column.ColumnIndex)).ToArray()
        );

        return new QueryResult<Row>(new ResultColumns(columns), () => Rows().GetEnumerator());

        IEnumerable<Row> Rows()
        {
            foreach (var constructor in constructors)
            {
                var values = new string[width];
                values[0] = constructor.MethodName;
                var signature = SchemaSourceSignature.Create(constructor);
                for (var index = 0; index < signature.Parameters.Length; index++)
                {
                    var param = signature.Parameters[index];
                    var suffix = param.HasDefaultValue
                        ? $" = {StructuralSqlLiteralFormatter.Format(param.DefaultValue)}"
                        : string.Empty;
                    values[index + 1] = $"{param.Name}: {param.ParameterType.FullName}{suffix}";
                }
                yield return new DescriptionConstructorRow(layout, values);
            }
        }
    }
}
