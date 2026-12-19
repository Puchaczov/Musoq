[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Directory,
    [Parameter(Mandatory)][string] $Version
)

. (Join-Path $PSScriptRoot 'Release.Common.ps1')

$head = git -C (Get-RepositoryRoot) rev-parse HEAD
if ($LASTEXITCODE) { throw 'Cannot identify the candidate commit.' }
$packages = @(Get-ReleasePackages)
$manifest = Get-Content -LiteralPath (Join-Path $Directory 'release-package-files.txt')
$expected = foreach ($package in $packages) {
    "$($package.PackageId).$Version.nupkg"
    "$($package.PackageId).$Version.snupkg"
}
if (Compare-Object $expected $manifest) { throw 'Release manifest does not match the registry.' }
$archives = Get-ChildItem -LiteralPath $Directory -File -Filter '*nupkg'
if (Compare-Object $expected $archives.Name) { throw 'Missing or unexpected archive.' }

foreach ($archive in $archives) {
    $zip = [IO.Compression.ZipFile]::OpenRead($archive.FullName)
    try {
        $spec = @($zip.Entries | Where-Object FullName -like '*.nuspec')
        if ($spec.Count -ne 1) { throw "Invalid nuspec inventory in $archive" }
        $reader = [IO.StreamReader]::new($spec[0].Open())
        try { [xml] $xml = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $metadata = $xml.package.metadata
        $id = $metadata.id
        if ($archive.BaseName -ne "$id.$Version" -or $metadata.version -ne $Version -or
            $metadata.repository.commit -ne $head) { throw "Unexpected identity or source revision in $archive" }

        $names = $zip.Entries.FullName
        $prefix = 'lib/net10.0'
        $symbol = $archive.Extension -eq '.snupkg'
        $extension = if ($symbol) { 'pdb' } else { 'dll' }
        if ($names -notcontains "$prefix/$id.$extension") { throw "Missing primary payload in $archive" }
        if ($id -eq 'Musoq.Evaluator') {
            if ($names -notcontains "$prefix/Musoq.Runtime.$extension" -or
                (!$symbol -and $names -notcontains "$prefix/Musoq.Runtime.xml")) {
                throw "Missing bundled Runtime payload in $archive"
            }
        }
        elseif ($names -match '/Musoq\.Runtime\.') { throw "Unexpected bundled Runtime in $archive" }
        if ($id -ne 'Musoq.Abstractions' -and $names -match '/Musoq\.Abstractions\.') {
            throw "Duplicate Abstractions payload in $archive"
        }
        if ($symbol) { continue }

        $dependencies = @($xml.SelectNodes("//*[local-name()='dependency']"))
        if ($id -eq 'Musoq.Abstractions' -and $dependencies.Count) { throw 'Abstractions must be dependency-free.' }
        $engine = @($dependencies | Where-Object id -like 'Musoq.*')
        foreach ($dependency in $engine) {
            if ($dependency.id -notin $packages.PackageId -or $dependency.version -ne $Version) {
                throw "Unexpected dependency $($dependency.id) $($dependency.version) in $archive"
            }
        }
        if ($id -eq 'Musoq.Plugins' -and $engine.Count) { throw 'Plugins must be independent of compiler packages.' }
        if ($id -eq 'Musoq.Schema' -and (Compare-Object @('Musoq.Abstractions','Musoq.Plugins') @($engine.id))) {
            throw 'Unexpected Schema dependency graph.'
        }
        if ($id -in 'Musoq.Schema','Musoq.Parser','Musoq.Evaluator','Musoq.Converter' -and
            $engine.id -notcontains 'Musoq.Abstractions') { throw "Missing Abstractions dependency in $archive" }
    }
    finally { $zip.Dispose() }
}
Write-Output "Verified $($archives.Count) archives at $head."
