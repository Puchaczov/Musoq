using System.Collections.Generic;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

public interface IProfiledRunnable
{
    ResultColumns ProfileColumns { get; }

    IEnumerable<Row> RunWithProfile(QueryRunContext context, QueryProfileRecorder profileRecorder);
}
