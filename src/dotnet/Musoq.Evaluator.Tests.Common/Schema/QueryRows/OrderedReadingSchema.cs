using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Reflection;
using SchemaConstructorInfo = Musoq.Schema.Reflection.ConstructorInfo;

namespace Musoq.Evaluator.Tests.Schema.QueryRows;

public sealed class OrderedReadingSchema(object?[][][] batches)
    : SchemaBase("readings", Library()),
        IQueryScopedRowSourceSchema,
        ISchemaProvider
{
    public Action? BeforeCommit { get; init; }
    public bool Decline { get; init; }
    public int WorkerLimit { get; private set; }
    public int Attempts { get; private set; }
    public int Commits { get; private set; }
    public int Replayed { get; private set; }

    public ISchema GetSchema(string name) => this;

    private static MethodsAggregator Library()
    {
        var manager = new MethodsManager();
        manager.RegisterLibraries(new LibraryBase());
        return new MethodsAggregator(manager);
    }

    public override SchemaMethodInfo[] GetRawConstructors(string name, SourceMetadataContext context) =>
        [new SchemaMethodInfo(name, SchemaConstructorInfo.Empty())];

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        new GeneratedQueryRowSampleTable([
            new SchemaColumn("Region", 0, typeof(string)),
            new SchemaColumn("Reading", 1, typeof(double?)),
            new SchemaColumn("Device", 2, typeof(int)),
            new SchemaColumn("Other", 3, typeof(double?)),
        ]);

    public override SourceDescriptor DescribeSource(
        string name,
        SourceDescribeContext context,
        params object?[] parameters
    ) =>
        base.DescribeSource(name, context, parameters) with
        {
            TransferCapabilities = SourceTransferCapabilities.QueryScopedRows,
            ExecutionPermissions = SourceExecutionPermissions.OrderedPartitions,
        };

    public RowSource<T> GetQueryScopedRowSource<T, TM, TA>(
        string name,
        QueryScopedRowSourceRequest request,
        TA parameters
    )
        where TM : struct, IQueryRowMaterializer<T>
        where TA : struct, ISourceArguments =>
        new Rows<T>(
            this,
            batches
                .Select(batch =>
                    batch
                        .Select(row =>
                        {
                            var reader = new GeneratedQueryRowSampleReader(row, request.Shape.Fields);
                            return TM.Materialize(ref reader);
                        })
                        .ToArray()
                )
                .ToArray()
        );

    private sealed class Rows<T>(OrderedReadingSchema owner, T[][] data) : RowSource<T>, IPartitionedRowSource<T>
    {
        public override IEnumerable<IReadOnlyList<T>> Chunks => data;

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<T> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            owner.Attempts++;
            owner.WorkerLimit = maximumParallelism;
            if (owner.Decline)
                return false;
            var serial = false;
            foreach (var batch in data)
            {
                token.ThrowIfCancellationRequested();
                if (!serial)
                {
                    var partial = consumer.CreatePartition();
                    foreach (var item in batch)
                        if (!partial.TryAdd(in item))
                            break;
                    owner.BeforeCommit?.Invoke();
                    if (consumer.TryCommit(partial))
                    {
                        owner.Commits++;
                        continue;
                    }
                    serial = true;
                }
                foreach (var item in batch)
                {
                    owner.Replayed++;
                    consumer.ConsumeSerial(in item);
                }
            }
            return true;
        }
    }
}
