param(capture: string)
select Measurement, Status, Observations, EventsLost, MissingStacks from dotnet.captureQuality($capture)
