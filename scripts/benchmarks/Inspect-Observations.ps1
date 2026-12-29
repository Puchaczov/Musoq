param([Parameter(Mandatory)][string]$IlSpyDll,[Parameter(Mandatory)][string]$Output,
 [string[]]$Cases=@('A08_DecimalAll','A08_DecimalPositive','A08_DoubleAll','A12_DoubleAll'),
 [ValidateSet(100,1000,10000,100000)][int]$Size=100000,
 [switch]$Text)
$ErrorActionPreference='Stop'
$tool=(Resolve-Path $IlSpyDll).Path
$probe=Join-Path $PSScriptRoot 'CoreProbe/bin/Release/net10.0/CoreProbe.dll'
if(Test-Path $Output){throw 'Use a fresh output directory.'}
$root=(New-Item -ItemType Directory $Output).FullName
if($Text -and !$PSBoundParameters.ContainsKey('Cases')){
    $Cases=Get-Content (Join-Path $PSScriptRoot '../../src/dotnet/generated-code-samples/text/manifest.sha256') |
        ForEach-Object { if($_ -cmatch '  EP_Text_([a-zA-Z_]+)_Disabled\.cs$'){ $Matches[1] } }
    if(!$Cases){throw 'No text cases in the manifest.'}
}
foreach($case in $Cases){
    if($Text){
        if($case -cnotmatch '^(Main|Feature|Project|Full)_[A-Za-z]+$'){throw "Invalid text case $case"}
    }elseif($case -notmatch '^A[0-9]{2}_(Double|Decimal)(All|Positive)$'){throw "Invalid case $case"}
    $folder=(New-Item -ItemType Directory (Join-Path $root $case)).FullName
    $id=if($Text){"EP_Text_$case"}else{"EP_P1_${case}Partitions"}
    $repeats=if($Text){32}else{180}
    foreach($tier in 'tiered','optimized'){
        $dest=Join-Path $folder $tier
        $start=[Diagnostics.ProcessStartInfo]::new('dotnet')
        $start.UseShellExecute=$false
        foreach($argument in @($probe,'observations',$id,"$Size",$dest,"$repeats")){$start.ArgumentList.Add($argument)}
        $start.Environment['DOTNET_TieredCompilation']=if($tier -eq 'tiered'){'1'}else{'0'}
        $start.Environment['DOTNET_JitDisasm']='ComputeShapeRows* Accumulate TryConsumePartitions TryAdd TryCommit ConsumeSerial MergeFrom FindOrAdd FindGroup Reserve ReserveBytes TryCharge'
        if($Text){
            $start.Environment['DOTNET_JitDisasm']='BuildCte* ComputeShapeRows* *ReadAt* *ReadCore* __MusoqTryReadRow __MusoqReadMetadata TryParse Read*Status FindPreparedPattern ParseNestedStatus *MoveNext*'
        }
        $start.Environment['DOTNET_JitDisasmAssemblies']="$id Musoq.Runtime Musoq.Benchmarks.Scenarios Musoq.Schema"
        $start.Environment['DOTNET_JitStdOutFile']=Join-Path $folder "$tier.asm"
        $process=[Diagnostics.Process]::Start($start)
        $process.WaitForExit()
        if($process.ExitCode){throw "Probe failed for $id"}
        dotnet $tool --disable-updatecheck -il "$dest/query.dll" > "$dest/query.il"
        $ilPattern=if($Text){'ITextInterpreterStatus'}else{'ComputeShapeRows_compiled'}
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$dest/query.il" -Pattern $ilPattern)){throw "Missing IL for $id"}
        $queryPattern=if($Text){"$id.CompiledQuery"}else{"$id.CompiledQuery:ComputeShapeRows"}
        if($Text -and !(Select-String -Path "$folder/$tier.asm" -Quiet -SimpleMatch -Pattern '; Assembly listing for method Musoq.Generated.Interpreters.')){throw "Missing interpreter listing for $id"}
        if(!(Select-String -Path "$folder/$tier.asm" -Quiet -SimpleMatch -Pattern $queryPattern)){throw "Missing native query for $id"}
    }
}
