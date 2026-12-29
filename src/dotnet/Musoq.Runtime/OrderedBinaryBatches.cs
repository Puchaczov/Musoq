using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Musoq.Plugins;

namespace Musoq.Runtime;

/// <summary>One complete binary batch with its exact prefix range for source-ordered checked addition.</summary>
public struct BinaryBatchTotals
{
    private long _total;
    private long _minimum;
    private long _maximum;
    private bool _hasValue;

    /// <summary>Number of records, including rows with no value.</summary>
    public int Count { get; private set; }

    /// <summary>Adds a losslessly widened integral field from the current validated batch.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(long? value)
    {
        Count = checked(Count + 1);
        if (!value.HasValue)
            return;
        _hasValue = true;
        _total = checked(_total + value.Value);
        _minimum = Math.Min(_minimum, _total);
        _maximum = Math.Max(_maximum, _total);
    }

    /// <summary>Checks every possible overflow in source order before publishing either result.</summary>
    public readonly void Commit(ref CountAllAggregateKernel.State count, ref SumAggregateKernel<long>.State sum)
    {
        var next = checked(count.Count + Count);
        if (_hasValue)
        {
            var initial = sum.HasValue ? sum.Value : 0L;
            _ = checked(initial + _minimum);
            _ = checked(initial + _maximum);
            sum.Value = checked(initial + _total);
            sum.HasValue = true;
        }
        count.Count = next;
    }
}

/// <summary>Decodes independent input rows, preserving source order for failures and checked reductions.</summary>
public static class OrderedBinaryBatches
{
    /// <summary>Workers finish with a borrowed chunk before its enumerator advances.</summary>
    public static IEnumerable<BinaryBatchTotals> Read<TRow, TReader>(
        IEnumerable<IReadOnlyList<TRow>> chunks,
        int degree,
        CancellationToken token,
        Func<TReader> create,
        Func<TRow, TReader, BinaryBatchTotals> read
    )
        where TReader : class
    {
        var width = Math.Clamp(degree, 1, 4);
        var readers = new TReader?[width];
        // The window bounds both read-ahead and retained row references independently of chunk size.
        const int window = 128;
        var results = new BinaryBatchTotals[window];
        var errors = new ExceptionDispatchInfo?[results.Length];
        var rows = new TRow[results.Length];
        var options = new ParallelOptions { MaxDegreeOfParallelism = width };
        var count = 0;
        Action<int> decode = Decode;
        token.ThrowIfCancellationRequested();
        foreach (var chunk in chunks)
        {
            token.ThrowIfCancellationRequested();
            var length = chunk.Count;
            for (var start = 0; start < length; )
            {
                if (width == 1 || length - start < 8)
                {
                    token.ThrowIfCancellationRequested();
                    yield return read(chunk[start++], readers[0] ??= create());
                    continue;
                }

                // Fetch references on the coordinator. Even a concurrent source can expose a serial indexer.
                count = Math.Min(results.Length, length - start);
                for (var i = 0; i < count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        rows[i] = chunk[start++];
                    }
                    catch (Exception error)
                    {
                        errors[i] = ExceptionDispatchInfo.Capture(error);
                        count = i + 1;
                        break;
                    }
                }
                Parallel.For(0, width, options, decode);
                for (var i = 0; i < count; i++)
                {
                    errors[i]?.Throw();
                    token.ThrowIfCancellationRequested();
                    yield return results[i];
                }
            }
        }

        void Decode(int lane)
        {
            for (var i = lane; i < count; i += width)
            {
                if (errors[i] is not null)
                    break;
                try
                {
                    token.ThrowIfCancellationRequested();
                    results[i] = read(rows[i], readers[lane] ??= create());
                }
                catch (Exception error)
                {
                    errors[i] = ExceptionDispatchInfo.Capture(error);
                    break;
                }
                finally
                {
                    rows[i] = default!;
                }
            }
        }
    }
}
