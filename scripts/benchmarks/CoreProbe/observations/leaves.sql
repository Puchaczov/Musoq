param(capture: string)
with bounds as (
    select ProcessId, Min(TimestampUs) as StartUs, Max(TimestampUs) as EndUs
    from dotnet.events($capture)
    where ProviderName = 'Musoq-Observation-Probe' and (EventId = 1 or EventId = 2)
    group by ProcessId
    having Count(*) = 2
)
select f.ModuleName, f.MethodName, Count(1) as Samples
from dotnet.threadSamples($capture) a
inner join bounds b on a.ProcessId = b.ProcessId
left outer join dotnet.stackFrames($capture) f on a.TraceId = f.TraceId and a.StackId = f.StackId and f.Depth = 0
where a.TimestampUs >= b.StartUs and a.TimestampUs < b.EndUs
group by f.ModuleName, f.MethodName
order by Samples desc
take 15
