# Requires an already-built Musoq.Benchmarks.Scenarios.dll containing FixtureProvider.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $ProviderAssembly,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string] $ExpectedSha256,
    [switch] $LegacyFixture
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$provider = (Resolve-Path -LiteralPath $ProviderAssembly).Path
if ((Get-FileHash -LiteralPath $provider).Hash -ne $ExpectedSha256) {
    throw 'The provider does not match the frozen binary.'
}
$hostPath = Join-Path $root ".artifacts/interval-provider/$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $hostPath | Out-Null
Copy-Item -LiteralPath $provider -Destination (Join-Path $hostPath 'Musoq.Benchmarks.Scenarios.dll')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'IntervalProviderCheck.cs') -Destination $hostPath
$constants = if ($LegacyFixture) { 'LEGACY_FIXTURE' } else { '' }
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <DefineConstants>$constants</DefineConstants>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../../src/dotnet/Musoq.Converter/Musoq.Converter.csproj" />
    <ProjectReference Include="../../../src/dotnet/Musoq.Runtime/Musoq.Runtime.csproj" />
    <Reference Include="Musoq.Benchmarks.Scenarios">
      <HintPath>Musoq.Benchmarks.Scenarios.dll</HintPath>
    </Reference>
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $hostPath 'Host.csproj') -Encoding utf8

dotnet run --project $hostPath -c Release --verbosity quiet
if ($LASTEXITCODE) { throw 'Interval compatibility host failed.' }
$loadedCopy = Join-Path $hostPath 'bin/Release/net10.0/Musoq.Benchmarks.Scenarios.dll'
if ((Get-FileHash -LiteralPath $loadedCopy).Hash -ne $ExpectedSha256) {
    throw 'The host used an unexpected assembly.'
}
Write-Output "Verified frozen provider SHA-256 $ExpectedSha256"
