[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Path,
    [string]$Target = [IO.Path]::GetFileNameWithoutExtension($Path),
    [switch]$Cli
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$findings = [Collections.Generic.List[object]]::new()
$counts = @{ firstParty = 0; thirdParty = 0; symbols = 0 }
$owned = '^(?:Musoq(?:\.|$)|Python\.Runtime$)'
# Match build directories rather than arbitrary paths in examples or runtime constants.
$buildRoot = [regex]::new(
    '(?i)[\\/]\.nuget[\\/]packages[\\/]|(?:[A-Z]:[\\/](?:repos|users|a|__w|agent|work|builds|projects|workspace)[\\/]|' +
    '/(?:workspace|home|Users|root|tmp|builds|__w|agent/_work)/|\\\\[^\\/\s]+[\\/])' +
    '(?:[\x20-\x7e]{0,384}?[\\/])?(?:src|obj|bin|\.artifacts|\.nuget|_work|Musoq[^\\/\s]*|packages)[\\/]',
    [Text.RegularExpressions.RegexOptions]::CultureInvariant,
    [TimeSpan]::FromSeconds(5))

function Add-Finding([string]$Entry, [string]$Reason, [bool]$Blocking) {
    $findings.Add([ordered]@{ entry = $Entry; category = $Reason; blocking = $Blocking })
}

function Test-VirtualPath([string]$Value) {
    return $Value -cmatch '^/_/[^/:\\][^:\\]*$' -and $Value -notmatch '/\.\.(/|$)'
}

function Read-Symbols($Stream, [string]$Entry) {
    $provider = [Reflection.Metadata.MetadataReaderProvider]::FromPortablePdbStream($Stream)
    try {
        $reader = $provider.GetMetadataReader()
        $counts.symbols++
        foreach ($handle in $reader.Documents) {
            $name = $reader.GetString($reader.GetDocument($handle).Name)
            if (-not (Test-VirtualPath $name) -and $name -match '^(?:[\\/]|[a-z]:)') {
                Add-Finding $Entry 'document-path' $true
                break
            }
        }
    }
    finally { $provider.Dispose() }
}

function Read-Binary($Stream, [string]$Entry, [bool]$FirstParty) {
    $pe = [Reflection.PortableExecutable.PEReader]::new($Stream)
    try {
        if ($pe.HasMetadata) {
            $reader = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
            $identity = $reader.GetString($reader.GetAssemblyDefinition().Name)
            $FirstParty = $FirstParty -or $identity -match $owned
        }
        elseif ($FirstParty) {
            # The native launchers come from the SDK apphost pack.
            if ($Entry -notmatch '^Musoq(?:\.Server\.Api)?\.exe$') { throw 'Missing assembly metadata' }
            $apphost = $false
            foreach ($record in $pe.ReadDebugDirectory()) {
                if ($record.Type -eq 'CodeView' -and
                    $pe.ReadCodeViewDebugDirectoryData($record).Path -match '(^|[\\/])apphost\.pdb$') {
                    $apphost = $true
                }
            }
            if (!$apphost) { throw 'Unrecognized native launcher' }
            $FirstParty = $false
        }
        if ($FirstParty) { $counts.firstParty++ } else { $counts.thirdParty++ }
        foreach ($record in $pe.ReadDebugDirectory()) {
            if ($record.Type -eq 'EmbeddedPortablePdb' -and $FirstParty) {
                Add-Finding $Entry 'embedded-symbols' $true
            }
            if ($record.Type -ne 'CodeView') { continue }
            $name = $pe.ReadCodeViewDebugDirectoryData($record).Path
            if ($name -notmatch '^[^\\/:]+\.pdb$' -and !((Test-VirtualPath $name) -and $name -like '*.pdb')) {
                Add-Finding $Entry 'codeview-path' $FirstParty
            }
        }
        if ($FirstParty) {
            $bytes = $Stream.GetBuffer()
            $length = [int]$Stream.Length
            if ($buildRoot.IsMatch([Text.Encoding]::Latin1.GetString($bytes, 0, $length)) -or
                $buildRoot.IsMatch([Text.Encoding]::Unicode.GetString($bytes, 0, $length)) -or
                $buildRoot.IsMatch([Text.Encoding]::Unicode.GetString($bytes, 1, $length - 1))) {
                Add-Finding $Entry 'build-root' $true
            }
        }
    }
    catch {
        if ($FirstParty) { throw }
        Add-Finding $Entry 'unreadable-dependency' $false
    }
    finally { $pe.Dispose() }
}

function Read-Archive($Archive, [string]$Prefix) {
    foreach ($item in $Archive.Entries) {
        $entry = $Prefix + $item.FullName
        $firstParty = [IO.Path]::GetFileNameWithoutExtension($item.Name) -match $owned
        $nested = !$Prefix -and $item.Name -eq 'Plugin.zip'
        if ($item.Name -like '*.pdb') {
            if ($Cli) { Add-Finding $entry 'standalone-symbols' $true; continue }
            if (!$firstParty) { continue }
        }
        elseif (!$nested -and $item.Name -notmatch '\.(dll|exe)$') { continue }

        $memory = [IO.MemoryStream]::new()
        try {
            $source = $item.Open()
            try { $source.CopyTo($memory) } finally { $source.Dispose() }
            $memory.Position = 0
            if ($nested) {
                $inner = [IO.Compression.ZipArchive]::new($memory, [IO.Compression.ZipArchiveMode]::Read)
                try { Read-Archive $inner "$entry/" } finally { $inner.Dispose() }
            }
            elseif ($item.Name -like '*.pdb') { Read-Symbols $memory $entry }
            else { Read-Binary $memory $entry $firstParty }
        }
        catch { Add-Finding $entry 'unreadable-metadata' $true }
        finally { $memory.Dispose() }
    }
}

$archive = [IO.Compression.ZipFile]::OpenRead($Path)
try { Read-Archive $archive '' } finally { $archive.Dispose() }
if (($Path -like '*.snupkg' -and !$counts.symbols) -or ($Path -notlike '*.snupkg' -and !$counts.firstParty)) { Add-Finding '' 'missing-first-party-content' $true }
$errorsFound = @($findings | Where-Object blocking)
$hash = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
$directory = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../../.artifacts/path-privacy/reports'))
$report = [ordered]@{
    artifact = [IO.Path]::GetFileName($Path)
    sha256 = $hash
    target = $Target
    counts = $counts
    passed = $errorsFound.Count -eq 0
    findings = $findings
}
$report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $directory.FullName "$hash.json") -Encoding utf8
if ($errorsFound.Count) {
    $summary = ($errorsFound | Select-Object -First 6 | ForEach-Object { "$($_.entry) [$($_.category)]" }) -join ', '
    throw "Build path privacy check failed for $($report.artifact) ($($errorsFound.Count) findings) — $summary"
}
