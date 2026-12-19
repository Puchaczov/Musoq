using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    private static readonly ResultColumns SettingDescriptionSchema = new(
        new Column("Name", typeof(string), 0),
        new Column("Required", typeof(bool), 1),
        new Column("Secret", typeof(bool), 2),
        new Column("Phases", typeof(string), 3),
        new Column("Status", typeof(string), 4),
        new Column("Description", typeof(string), 5)
    );

    public static IQueryResult<Row> GetSourceRuntimeSettingsDescription(
        IReadOnlyList<SourceRuntimeSettingDescription> descriptions,
        CancellationToken token
    )
    {
        ArgumentNullException.ThrowIfNull(descriptions);
        token.ThrowIfCancellationRequested();

        return new QueryResult<Row>(SettingDescriptionSchema, () => Rows().GetEnumerator());
        IEnumerable<Row> Rows()
        {
            foreach (var description in descriptions.OrderBy(static item => item.Name))
            {
                token.ThrowIfCancellationRequested();
                yield return new DescriptionSourceRuntimeSettingRow(
                    description.Name,
                    description.Required,
                    description.Secret,
                    description.Phases.ToString(),
                    description.Status.ToString(),
                    description.Description
                );
            }
        }
    }
}
