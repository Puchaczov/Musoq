param(capture: string)
with bounds as (
    select ProcessId, Min(TimestampUs) as StartUs, Max(TimestampUs) as EndUs
    from dotnet.events($capture)
    where ProviderName = 'Musoq-Observation-Probe' and (EventId = 1 or EventId = 2)
    group by ProcessId
    having Count(*) = 2
)
select f.ModuleName, f.MethodName, Count(1) as FrameHits
from dotnet.threadSamples($capture) a
inner join bounds b on a.ProcessId = b.ProcessId
inner join dotnet.stackFrames($capture) f on a.TraceId = f.TraceId and a.StackId = f.StackId
where a.TimestampUs >= b.StartUs and a.TimestampUs < b.EndUs
  and (f.MethodName like '%ReadAt%' or f.MethodName like '%BuildCte%' or f.MethodName like '%TryParse%'
    or f.MethodName like '%Status%' or f.MethodName like '%ParseNested%' or f.MethodName like '%ToArray%')
group by f.ModuleName, f.MethodName
order by FrameHits desc
take 15
