[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$work = Join-Path $root ('.artifacts/runtime-extraction/standalone/' + [guid]::NewGuid().ToString('N'))
$fixtures = Join-Path $work 'fixtures'
$isolated = Join-Path $work 'isolated'
$negative = Join-Path $work 'missing-runtime'
New-Item -ItemType Directory -Path $fixtures, $negative | Out-Null
Write-Output "Evidence $work"

function Assert-StandaloneAssemblies([string[]] $Names) {
    $forbidden = $Names -match '^(Musoq\.(Evaluator|Converter|Targets)|Microsoft\.CodeAnalysis)(\.|$)'
    if ($forbidden) { throw "Compiler dependency detected in isolated execution. $forbidden" }
    if ($Names -notcontains 'Musoq.Runtime') { throw 'Missing runtime assembly' }
}

dotnet run --project (Join-Path $PSScriptRoot 'Compiler') -c Release --verbosity quiet -- $fixtures
if ($LASTEXITCODE) { throw 'Fixture compilation or normal execution failed.' }
dotnet build (Join-Path $PSScriptRoot 'Host') -c Release --nologo --verbosity quiet "-p:FixtureDirectory=$fixtures" -o $isolated
if ($LASTEXITCODE) { throw 'Isolated host build failed.' }

$files = Get-ChildItem -LiteralPath $isolated -File
$assemblies = ($files | Where-Object Extension -eq '.dll').BaseName
Assert-StandaloneAssemblies $assemblies
foreach ($forbidden in 'Musoq.Evaluator', 'Musoq.Targets.CSharpClr', 'Musoq.Converter', 'Microsoft.CodeAnalysis.CSharp') {
    try {
        Assert-StandaloneAssemblies ($assemblies + $forbidden)
        throw "Accepted forbidden reference $forbidden"
    }
    catch {
        if ($_.Exception.Message -notlike "Compiler dependency detected*$forbidden") { throw }
    }
}

# Execute with the application base as the working directory. Only query fixtures and
# expected data are consumed from the sibling directory.
Push-Location $isolated
try {
    dotnet ./Host.dll $fixtures
    if ($LASTEXITCODE) { throw 'Isolated execution failed.' }
    Assert-StandaloneAssemblies (Get-Content (Join-Path $fixtures 'loaded.txt'))
}
finally { Pop-Location }

$files | Where-Object Name -ne 'Musoq.Runtime.dll' | Copy-Item -Destination $negative
$missingLog = Join-Path $work 'missing-runtime.log'
dotnet (Join-Path $negative 'Host.dll') $fixtures *> $missingLog
if ($LASTEXITCODE -eq 0 -or !(Select-String 'Musoq\.Runtime,' $missingLog)) {
    throw 'The negative control did not identify missing Musoq.Runtime.'
}
Write-Output 'Verified generated references, isolated files, loaded assemblies and negative controls.'
exit 0
