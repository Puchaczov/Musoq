param(capture: string)
select ProcessId, EventId, EventName, TimestampUs from dotnet.events($capture) where ProviderName = 'Musoq-Observation-Probe' order by TimestampUs
