using System.Threading.Tasks;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

/// <summary>
///     Optional asynchronous per-run table execution contract.
/// </summary>
public interface IContextAsyncTableRunnable : IContextTableRunnable
{
    ValueTask<Table> RunAsync(QueryRunContext context);
}
