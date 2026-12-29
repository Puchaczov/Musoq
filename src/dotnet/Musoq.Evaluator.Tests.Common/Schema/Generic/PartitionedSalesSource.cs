using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Schema.Generic;

public sealed record Sale(
    string? Region,
    int? Product,
    decimal? Amount,
    int Units = 1,
    double Rate = 1d,
    int Dept = 1,
    int Team = 2,
    string Code = "A",
    int Batch = 4
);

public sealed class PartitionedSalesSource(params Sale[][] batches) : RowSource<Sale>, IPartitionedRowSource<Sale>
{
    public int Attempts { get; private set; }
    public int Replayed { get; private set; }
    public int Enumerations { get; private set; }
    public bool Decline { get; init; }
    public bool Stored { get; init; }
    public Func<Sale, int>? StringKeyHint { get; init; }
    public int HintedRows { get; private set; }

    public ISchemaProvider Provider(
        SourceExecutionPermissions permissions = SourceExecutionPermissions.OrderedPartitions
    )
    {
        var table = new GenericEntityTable<Sale>();
        var schema = new GenericSchema<LibraryBase>(
            new Dictionary<string, (ISchemaTable, object)> { ["sales"] = (table, this) },
            executionPermissions: permissions
        );
        return new GenericSchemaProvider(new Dictionary<string, ISchema> { ["#schema"] = schema });
    }

    public override IEnumerable<IReadOnlyList<Sale>> Chunks
    {
        get
        {
            if (!Stored)
                return Enumerate();
            Enumerations++;
            return batches;
        }
    }

    private IEnumerable<IReadOnlyList<Sale>> Enumerate()
    {
        Enumerations++;
        foreach (var batch in batches)
            yield return batch;
    }

    public bool TryConsumePartitions(
        IOrderedPartitionConsumer<Sale> consumer,
        int maximumParallelism,
        CancellationToken token
    )
    {
        Attempts++;
        if (Decline)
            return false;

        var serial = false;
        foreach (var window in batches.Chunk(maximumParallelism))
        {
            var partials = new IRowPartition<Sale>[window.Length];
            if (!serial)
            {
                // Invert completion order deliberately. Commit order must still match input order.
                for (var index = window.Length - 1; index >= 0; index--)
                {
                    token.ThrowIfCancellationRequested();
                    var partial = partials[index] = consumer.CreatePartition();
                    var hinted = partial as IStringKeyPartition<Sale>;
                    foreach (var row in window[index])
                    {
                        if (StringKeyHint is { } getHint && hinted is { AcceptsStringKeyHints: true })
                        {
                            HintedRows++;
                            if (!hinted.TryAdd(in row, getHint(row)))
                                break;
                        }
                        else if (!partial.TryAdd(in row))
                            break;
                    }
                }
            }

            for (var index = 0; index < window.Length; index++)
            {
                if (!serial && consumer.TryCommit(partials[index]))
                    continue;
                serial = true;
                foreach (var row in window[index])
                {
                    Replayed++;
                    consumer.ConsumeSerial(in row);
                }
            }
        }
        return true;
    }
}
