using System.Globalization;
using System.Text;
using System.Text.Json;
using Musoq.Abstractions.Diagnostics;
using Musoq.Benchmarks.Scenarios;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;

internal static class Results
{
    internal static ISchemaProvider Provider(string id) =>
        id.StartsWith("B", StringComparison.Ordinal)
            ? FixtureCatalog.Prepare(ScenarioCatalog.Get(id), 32).CreateSchemaProvider()
            : new FixtureProvider(32);

    internal static string Read(string id, CompiledQuery query)
    {
        if (id == "B23_Parameters")
            query.TypedParameters.Set("minimum", 7);
        if (id == "Structural")
            query.TypedParameters.SetJson("items", JsonElement.Parse("""[{"Id":7,"Amount":2}]"""));

        if (id is "RecursiveLimit" or "ScalarDescriptionFailure")
        {
            try
            {
                var unexpected = query.Run();
                _ = Describe(unexpected);
                throw new InvalidOperationException($"Expected a diagnostic for {id}.");
            }
            catch (ColumnMustBeAnArrayOrImplementIEnumerableException failure) when (id == "ScalarDescriptionFailure")
            {
                return MusoqErrorEnvelopeFormatter.FormatJson(MusoqErrorEnvelope.FromException(failure));
            }
            catch (RecursiveCteLimitExceededException failure)
                when (id == "RecursiveLimit"
                    && failure.Code == DiagnosticCode.MQ7007_RecursiveCteIterationLimitExceeded
                    && failure.ConfiguredLimit == 2
                )
            {
                return MusoqErrorEnvelopeFormatter.FormatJson(MusoqErrorEnvelope.FromException(failure));
            }
        }

        if (id == "MissingParameter")
        {
            try
            {
                var unexpected = query.Run();
                _ = unexpected.Count();
                throw new InvalidOperationException("Missing parameter was accepted.");
            }
            catch (Musoq.Runtime.Exceptions.QueryExecutionException failure)
                when (failure.InnerException is Musoq.Runtime.Exceptions.ScriptParameterBindingException binding)
            {
                return binding.Code.ToString();
            }
        }
        var table = query.Run();
        var result = Describe(table);
        if (id == "B01_Scan")
            VerifyLifecycle(query, result).GetAwaiter().GetResult();
        if (id == "Profile")
        {
            var profile = query.RunWithProfile();
            var profiled = profile.Rows;
            if (Describe(profiled) != result || profile.Profile.Sources.Count == 0)
                throw new InvalidOperationException("Profiling changed the result or omitted the source.");
        }
        return result;
    }

    private static async Task VerifyLifecycle(CompiledQuery query, string expected)
    {
        var updates = 0;
        query.QueryProgress += (_, _) => Interlocked.Increment(ref updates);
        var asyncResult = query.RunAsync(
            new QueryProgressOptions { RowsPerUpdate = 1, MinimumInterval = TimeSpan.Zero }
        );
        var text = Header(asyncResult.Columns);
        var visitor = new Values(text);
        await foreach (var row in asyncResult)
        {
            row.VisitColumns(ref visitor);
            text.AppendLine();
        }
        if (text.ToString() != expected || updates == 0)
            throw new InvalidOperationException("Async results or progress differ.");
        try
        {
            var unexpected = query.Run(new CancellationToken(true));
            throw new InvalidOperationException("Pre-cancelled query succeeded.");
        }
        catch (OperationCanceledException) { }
    }

    private static StringBuilder Header(IReadOnlyList<ISchemaColumn> columns)
    {
        var text = new StringBuilder();
        foreach (var column in columns)
            text.Append(column.ColumnName).Append('/').Append(column.ColumnType).Append(';');
        text.AppendLine();
        return text;
    }

    private static string Describe(IQueryResult<IReadOnlyRow> rows)
    {
        var text = Header(rows.Columns);
        var values = new Values(text);
        foreach (var row in rows)
        {
            row.VisitColumns(ref values);
            text.AppendLine();
        }
        return text.ToString();
    }

    private readonly struct Values(StringBuilder text) : IColumnValueVisitor
    {
        public void Visit<T>(int columnIndex, in T value)
        {
            var formatted = value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
            text.Append(columnIndex)
                .Append('/')
                .Append(typeof(T))
                .Append('/')
                .Append(formatted?.Length ?? -1)
                .Append(':')
                .Append(formatted)
                .Append(';');
        }
    }
}
