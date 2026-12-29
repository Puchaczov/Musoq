param(capture: string)
with bounds as (
    select ProcessId, Min(TimestampUs) as StartUs, Max(TimestampUs) as EndUs
    from dotnet.events($capture)
    where ProviderName = 'Musoq-Observation-Probe' and (EventId = 1 or EventId = 2)
    group by ProcessId
    having Count(*) = 2
)
select a.TypeName, Sum(a.AllocationAmountBytes) as SampledBytes
from dotnet.allocations($capture) a
inner join bounds b on a.ProcessId = b.ProcessId
where a.TimestampUs >= b.StartUs and a.TimestampUs < b.EndUs
group by a.TypeName
order by SampledBytes desc
take 15
