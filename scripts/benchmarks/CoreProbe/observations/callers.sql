-- Whole capture, including compilation and warmup. Confirm the assembly before attribution.
param(capture: string)
select Measurement, Caller, Callee, Samples
from dotnet.callers($capture, 'ComputeShapeRows')
order by Samples desc
take 10
