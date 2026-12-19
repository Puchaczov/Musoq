#requires -Version 7.2
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string] $RuntimeIdentifier = 'win-x64',
    [string] $OutputPath = '.artifacts/issue231/qualification',
    [switch] $UseEnvironmentalTools,
    [switch] $Measure
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$output = [IO.Path]::GetFullPath($OutputPath, $root)
$run = Join-Path $output ([guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($run)
Write-Host "Evidence $run"
$cases = @(& (Join-Path $PSScriptRoot 'Cases/Corpus.ps1'))
if (!$cases.Count -or ($cases.Id | Group-Object | Where-Object Count -ne 1)) { throw 'Empty or duplicate cases' }
$cases | ConvertTo-Json -Depth 4 | Set-Content "$run/cases.json"
$env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
dotnet --info > "$run/environment.txt"
if ($LASTEXITCODE) { throw 'A working .NET SDK is required.' }
$revision = git -C $root rev-parse HEAD
if ($LASTEXITCODE) { throw 'Could not identify the source revision.' }
"Revision $revision", "RID $RuntimeIdentifier", "Configuration $Configuration" | Add-Content "$run/environment.txt"
git -C $root status --short | Add-Content "$run/environment.txt"
if ($UseEnvironmentalTools -and $RuntimeIdentifier -like 'win-*') {
    $linker = Get-Command link.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if (!$linker -or !$env:LIB) { throw 'Configure the Visual C++ linker and Windows SDK LIB paths first.' }
    "Linker $($linker.Path) $($linker.Version)" | Add-Content "$run/environment.txt"
    foreach ($library in 'kernel32.lib','ucrt.lib','libcmt.lib') {
        if (!($env:LIB -split ';' | Where-Object { $_ -and (Test-Path -LiteralPath (Join-Path $_ $library)) })) {
            throw "Native build tools are missing $library"
        }
    }
}
$failures = [Collections.Generic.List[string]]::new()
$results = [Collections.Generic.List[object]]::new()

function Invoke-Consumer([string] $Exe, [string] $Sql, [switch] $Timing) {
    $info = [Diagnostics.ProcessStartInfo]::new($Exe)
    $info.RedirectStandardOutput = $info.RedirectStandardError = $true
    $info.UseShellExecute = $false
    $info.ArgumentList.Add($Sql)
    if ($Timing) { $info.ArgumentList.Add('--measure') }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $proc = [Diagnostics.Process]::Start($info)
    try {
        $stdout = $proc.StandardOutput.ReadToEndAsync()
        $stderr = $proc.StandardError.ReadToEndAsync()
        if (!$proc.WaitForExit(30000)) {
            $proc.Kill($true)
            throw "Timed out running $Exe"
        }
        $timer.Stop()
        [pscustomobject]@{
            Code = $proc.ExitCode; Text = $stdout.Result; Error = $stderr.Result
            Milliseconds = $timer.Elapsed.TotalMilliseconds
        }
    } finally { $proc.Dispose() }
}

foreach ($profile in 'MinimalConsumer', 'InspectionConsumer') {
    $reference = @{}
    foreach ($mode in 'managed','trimmed','native') {
        $target = "$profile-$mode"
        $dir = Join-Path $run $target
        [void][IO.Directory]::CreateDirectory($dir)
        $publish = @(
            'publish', (Join-Path $PSScriptRoot $profile), '-c', $Configuration, '-r', $RuntimeIdentifier,
            '--self-contained', 'true', '--nologo', '--verbosity', 'quiet', '--artifacts-path', "$dir/build",
            '-o', "$dir/out", '-p:TrimmerSingleWarn=false',
            "-p:PublishAot=$($mode -eq 'native')", "-p:PublishTrimmed=$($mode -ne 'managed')"
        )
        if ($mode -eq 'trimmed') { $publish += '-p:TrimMode=full' }
        if ($UseEnvironmentalTools) { $publish += '-p:IlcUseEnvironmentalTools=true' }
        $publish | ConvertTo-Json | Set-Content "$dir/arguments.json"
        & dotnet @publish *> "$dir/publish.log"
        if ($LASTEXITCODE) {
            Get-Content "$dir/publish.log" -Tail 10 | Write-Host
            $failures.Add("$target publish failed, see $dir/publish.log")
            continue
        }
        $warnings = @(Select-String -Path "$dir/publish.log" -Pattern 'warning (IL|CS)\d+' | ForEach-Object Line)
        if ($warnings.Count) { $failures.Add("$target emitted $($warnings.Count) warnings") }
        $warnings | Set-Content "$dir/warnings.txt"
        $exe = Join-Path "$dir/out" $(if ($RuntimeIdentifier -like 'win-*') { "$profile.exe" } else { $profile })
        if ($profile -eq 'InspectionConsumer') {
            # Managed extension members are discovered automatically only without trimming.
            $extension = Invoke-Consumer $exe '--extensions'
            $visits = if ($mode -eq 'managed') { '3' } else { '2' }
            if ($extension.Error -or $extension.Code -or $extension.Text.Trim() -ne $visits) {
                $failures.Add("$target unexpected extension traversal, expected $visits visits")
            }
        }
        $bytes = (Get-ChildItem "$dir/out" -File -Recurse | Measure-Object Length -Sum).Sum
        $exeBytes = (Get-Item -LiteralPath $exe).Length
        Write-Host "$target $exeBytes executable bytes, $bytes total bytes, $($warnings.Count) warnings"
        foreach ($case in $cases) {
            $id = $case.Id
            $result = Invoke-Consumer $exe $case.Sql
            $result.Text | Set-Content "$dir/$id.txt" -NoNewline
            if ($result.Error) { $result.Error | Set-Content "$dir/$id.stderr" }
            $issues = [Collections.Generic.List[string]]::new()
            if ($result.Code -ne $case.ExitCode -or $result.Error) { $issues.Add("exit $($result.Code) or stderr") }
            $expected = if ($case.ExitCode) { 'HasErrors=True' } else { 'HasErrors=False, HasRoot=True' }
            if (!$result.Text.Contains($expected)) { $issues.Add($expected) }
            $snapshot = $result.Text
            if ($profile -eq 'InspectionConsumer') {
                $dynamic = "dynamic=$($mode -ne 'native')"
                if (!$snapshot.StartsWith($dynamic)) { $issues.Add($dynamic) }
                $snapshot = $snapshot -replace '^dynamic=\w+\r?\n',''
                foreach ($fact in $case.Expect) {
                    if ($fact.StartsWith('field=') -or $fact.StartsWith('projection=')) {
                        if (($snapshot -split '\r?\n') -cnotcontains $fact) { $issues.Add("missing exact $fact") }
                    } elseif (!$snapshot.Contains($fact)) { $issues.Add("missing $fact") }
                }
                if ($Measure -and $id -in 'P001','N001','I001','Q010','Q003','Q009','Deep8','Deep64') {
                    $sample = Invoke-Consumer $exe $case.Sql -Timing
                    if ($sample.Code -or $sample.Error) { $issues.Add('measurement failed') }
                    $sample.Text | Set-Content "$dir/$id.metrics"
                }
            }
            if ($mode -eq 'managed') { $reference[$id] = $snapshot }
            elseif ($reference[$id] -cne $snapshot) { $issues.Add('differs from managed') }
            if ($issues.Count) { $failures.Add("$target $id $($issues -join ', ')") }
            $results.Add([pscustomobject]@{
                Target=$target; Id=$id; ExitCode=$result.Code; Milliseconds=$result.Milliseconds
                ExecutableBytes=$exeBytes; Bytes=$bytes; Warnings=$warnings.Count; Issues=$issues -join ', '
            })
        }
    }
}
if ($results.Count -ne 6 * $cases.Count) { $failures.Add("Incomplete matrix, ran $($results.Count) cases") }
$results | Export-Csv "$run/results.csv" -NoTypeInformation
$failures | Set-Content "$run/failures.txt"
if ($failures.Count) {
    $failures | Select-Object -First 12 | Write-Host
    throw "$($failures.Count) qualification failures. See $run"
}
Write-Host "Passed $($results.Count) cases."
