[CmdletBinding()]
param([ValidateRange(1, 100)][int] $Iterations = 5)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$standalone = Join-Path $PSScriptRoot '../Standalone'
$work = Join-Path $root ('.artifacts/runtime-extraction/probes/' + [guid]::NewGuid().ToString('N'))
$fixtures = Join-Path $work 'fixtures'
$isolated = Join-Path $work 'isolated'
$normal = Join-Path $work 'normal'
New-Item -ItemType Directory -Path $fixtures | Out-Null
Write-Output "Evidence $work"

dotnet run --project (Join-Path $standalone 'Compiler') -c Release --verbosity quiet -- $fixtures --probe
if ($LASTEXITCODE) { throw 'Fixture compilation failed.' }
dotnet build (Join-Path $standalone 'Host') -c Release --nologo --verbosity quiet "-p:FixtureDirectory=$fixtures" -o $isolated
if ($LASTEXITCODE) { throw 'Isolated build failed.' }
dotnet build $PSScriptRoot -c Release --nologo --verbosity quiet -o $normal
if ($LASTEXITCODE) { throw 'Normal build failed.' }

$forbidden = '^(Musoq\.(Parser|Formatter|Evaluator|Converter|Targets)|Microsoft\.CodeAnalysis)(\.|$)'
if ((Get-ChildItem $isolated -File).BaseName -match $forbidden) { throw 'Unexpected compiler file.' }
Copy-Item (Join-Path $fixtures 'Probe.json') $isolated
for ($i = 0; $i -lt $Iterations; $i++) {
    foreach ($mode in @('normal', 'isolated')) {
        $directory = Join-Path $work $mode
        [string[]] $arguments = if ($mode -eq 'normal') { Join-Path $normal 'RuntimeProbe.dll' }
        else { @((Join-Path $isolated 'Host.dll'), $isolated, '--probe') }
        $timer = [Diagnostics.Stopwatch]::StartNew()
        $json = dotnet @arguments
        $timer.Stop()
        if ($LASTEXITCODE) { throw "Probe failed for $mode" }
        $result = $json | ConvertFrom-Json
        if ($mode -eq 'isolated' -and ($result.assemblies -match $forbidden -or $result.mode -ne 'standalone')) {
            throw 'Unexpected standalone result.'
        }
        $result | Add-Member -NotePropertyName processMs -NotePropertyValue $timer.Elapsed.TotalMilliseconds
        $files = Get-ChildItem $directory -File -Recurse | Where-Object Extension -in '.dll', '.json'
        $result | Add-Member -NotePropertyName payloadBytes -NotePropertyValue ($files | Measure-Object Length -Sum).Sum
        $result | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $work "$mode-$i.json")
    }
}
