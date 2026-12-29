param(capture: string)
with bounds as (
    select ProcessId, Min(TimestampUs) as StartUs, Max(TimestampUs) as EndUs
    from dotnet.events($capture)
    where ProviderName = 'Musoq-Observation-Probe' and (EventId = 1 or EventId = 2)
    group by ProcessId
    having Count(*) = 2
)
select a.ProcessId, Count(1) as Occurrences, Sum(a.DurationUs) as WaitUs
from dotnet.contentions($capture) a
inner join bounds b on a.ProcessId = b.ProcessId
where a.StartUs >= b.StartUs and a.StartUs < b.EndUs
group by a.ProcessId
order by WaitUs desc
take 15
