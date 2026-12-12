using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

/// <summary>
///     Optional profiling contract that receives the complete per-run context.
/// </summary>
public interface IContextProfiledRunnable
{
    Table RunWithProfile(QueryRunContext context, QueryProfileRecorder profileRecorder);
}
