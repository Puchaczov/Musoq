param(capture: string)
select MethodName, OptimizationTier, CompilationCount, TotalJitUs, NativeCodeBytes
from dotnet.jitSummary($capture)
where MethodName like '%ReadAt%' or MethodName like '%__Musoq%' or MethodName like '%Interpret%' or MethodName like '%BuildCte%' or MethodName like '%ComputeShapeRows%'
order by TotalJitUs desc
take 10
