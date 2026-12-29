param(capture: string)
select MethodName, OptimizationTier, CompilationCount, TotalJitUs, NativeCodeBytes
from dotnet.jitSummary($capture)
where MethodName like '%Scan%' or MethodName like '%__Musoq%' or MethodName like '%Search%' or MethodName like '%Consume%' or MethodName like '%ComputeShapeRows%'
order by TotalJitUs desc
take 10
