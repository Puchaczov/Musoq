namespace Musoq.Schema.DataSources;

// Coordinator callbacks run inside the source's read boundary. Preserve execution exceptions as such.
internal sealed class OrderedPartitionGuard<T>(IOrderedPartitionConsumer<T> inner) : IOrderedPartitionConsumer<T>
{
    public Exception? ConsumerFailure { get; private set; }

    public IRowPartition<T> CreatePartition() => inner.CreatePartition();

    public bool TryCommit(IRowPartition<T> partition)
    {
        try
        {
            return inner.TryCommit(partition);
        }
        catch (Exception error)
        {
            ConsumerFailure = error;
            throw;
        }
    }

    public void ConsumeSerial(scoped in T row)
    {
        try
        {
            inner.ConsumeSerial(in row);
        }
        catch (Exception error)
        {
            ConsumerFailure = error;
            throw;
        }
    }
}
