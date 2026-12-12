using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

public interface IProfiledRunnable
{
    Table RunWithProfile(CancellationToken token, QueryProfileRecorder profileRecorder);
}
