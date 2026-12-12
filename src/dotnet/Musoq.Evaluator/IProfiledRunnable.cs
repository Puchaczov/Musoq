using System.Threading;
using Musoq.Evaluator.Diagnostics;
using Musoq.Runtime.Tables;

namespace Musoq.Evaluator;

public interface IProfiledRunnable
{
    Table RunWithProfile(CancellationToken token, QueryProfileRecorder profileRecorder);
}
