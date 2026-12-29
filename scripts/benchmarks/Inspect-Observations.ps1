param([Parameter(Mandatory)][string]$IlSpyDll,[Parameter(Mandatory)][string]$Output,
 [string[]]$Cases=@('A08_DecimalAll','A08_DecimalPositive','A08_DoubleAll','A12_DoubleAll'),
 [ValidateSet(100,10000,100000)][int]$Size=100000)
$ErrorActionPreference='Stop'
$tool=(Resolve-Path $IlSpyDll).Path
$probe=Join-Path $PSScriptRoot 'CoreProbe/bin/Release/net10.0/CoreProbe.dll'
if(Test-Path $Output){throw 'Use a fresh output directory.'}
$root=(New-Item -ItemType Directory $Output).FullName
foreach($case in $Cases){
    if($case -notmatch '^A[0-9]{2}_(Double|Decimal)(All|Positive)$'){throw "Invalid case $case"}
    $folder=(New-Item -ItemType Directory (Join-Path $root $case)).FullName
    $id="EP_P1_${case}Partitions"
    foreach($tier in 'tiered','optimized'){
        $dest=Join-Path $folder $tier
        $start=[Diagnostics.ProcessStartInfo]::new('dotnet')
        $start.UseShellExecute=$false
        foreach($argument in @($probe,'observations',$id,"$Size",$dest,'180')){$start.ArgumentList.Add($argument)}
        $start.Environment['DOTNET_TieredCompilation']=if($tier -eq 'tiered'){'1'}else{'0'}
        $start.Environment['DOTNET_JitDisasm']='ComputeShapeRows* Accumulate TryConsumePartitions TryAdd TryCommit ConsumeSerial MergeFrom FindOrAdd FindGroup Reserve ReserveBytes TryCharge'
        $start.Environment['DOTNET_JitDisasmAssemblies']="$id Musoq.Runtime Musoq.Benchmarks.Scenarios"
        $start.Environment['DOTNET_JitStdOutFile']=Join-Path $folder "$tier.asm"
        $process=[Diagnostics.Process]::Start($start)
        $process.WaitForExit()
        if($process.ExitCode){throw "Probe failed for $id"}
        dotnet $tool -il "$dest/query.dll" > "$dest/query.il"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$dest/query.il" -Pattern 'ComputeShapeRows_compiled')){throw "Missing IL for $id"}
        if(!(Select-String -Path "$folder/$tier.asm" -Quiet -SimpleMatch -Pattern "$id.CompiledQuery:ComputeShapeRows")){throw "Missing native query for $id"}
    }
}
