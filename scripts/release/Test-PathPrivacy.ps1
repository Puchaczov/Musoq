using namespace System.Reflection.Metadata
using namespace System.Reflection.Metadata.Ecma335
using namespace System.Reflection.PortableExecutable

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../.artifacts/path-privacy'))
$work = [IO.Directory]::CreateDirectory((Join-Path $root ([guid]::NewGuid().ToString('N'))))

function New-Fixture([string]$Identity, [string]$Pdb, [string]$Literal = '', [switch]$Embedded) {
    $metadata = [MetadataBuilder]::new()
    $name = $metadata.GetOrAddString($Identity)
    $guid = [GuidHandle]::new()
    [void]$metadata.AddModule(0, $name, $metadata.GetOrAddGuid([guid]::NewGuid()), $guid, $guid)
    [void]$metadata.AddAssembly($name, [version]'1.0.0.0', [StringHandle]::new(), [BlobHandle]::new(), 0, 0)
    if ($Literal.StartsWith('utf8:')) { [void]$metadata.GetOrAddString($Literal.Substring(5)) }
    else { [void]$metadata.GetOrAddUserString($Literal) }
    $debug = [DebugDirectoryBuilder]::new()
    $debug.AddCodeViewEntry($Pdb, [BlobContentId]::new([guid]::NewGuid(), 1), 256)
    if ($Embedded) { $debug.AddEmbeddedPortablePdbEntry([BlobBuilder]::new(), 256) }
    $builder = [ManagedPEBuilder]::new([PEHeaderBuilder]::CreateLibraryHeader(),
        [MetadataRootBuilder]::new($metadata), [BlobBuilder]::new(), $null, $null, $null, $debug)
    $image = [BlobBuilder]::new()
    [void]$builder.Serialize($image)
    return ,$image.ToArray()
}

function Add-Entry($Archive, $Name, [byte[]]$Bytes) {
    $output = $Archive.CreateEntry($Name).Open()
    try { $output.Write($Bytes, 0, $Bytes.Length) } finally { $output.Dispose() }
}

function Assert-Case($Case, [byte[]]$Bytes, $Expected, $Entry = 'Extensions/test/renamed.dll') {
    $path = Join-Path $work.FullName "$Case.zip"
    $archive = [IO.Compression.ZipFile]::Open($path, 'Create')
    try {
        Add-Entry $archive 'Musoq.Sample.dll' (New-Fixture 'Musoq.Sample' '/_/src/Musoq.Sample.pdb' '/usr/bin/python')
        Add-Entry $archive 'Other.dll' (New-Fixture 'Other' '/Users/example/src/Other.pdb')
        Add-Entry $archive $Entry $Bytes
    }
    finally { $archive.Dispose() }

    $failure = $null
    try { & (Join-Path $PSScriptRoot 'Assert-PathPrivacy.ps1') -Path $path -Cli }
    catch { $failure = $_.Exception.Message }
    $hash = (Get-FileHash $path).Hash.ToLowerInvariant()
    $report = Get-Content (Join-Path $root "reports/$hash.json") -Raw | ConvertFrom-Json
    if (!$Expected) {
        if ($failure -or !$report.passed) { throw "Unexpected rejection of $Case $failure" }
    }
    elseif (!$failure -or $report.passed -or !$failure.Contains("[$Expected]")) {
        throw "Expected $Expected for $Case, received $failure"
    }
    if (!@($report.findings | Where-Object { !$_.blocking -and $_.entry -eq 'Other.dll' }).Count) {
        throw 'Missing upstream finding'
    }
}

Assert-Case bare (New-Fixture Musoq.Sample 'local.pdb') ''
Assert-Case windows (New-Fixture Musoq.Sample 'D:\repos\sample\obj\x.pdb') 'codeview-path'
Assert-Case runner (New-Fixture Musoq.Sample 'D:\a\sample\sample\obj\x.pdb') 'codeview-path'
Assert-Case unc (New-Fixture Musoq.Sample '\\host\share\x.pdb') 'codeview-path'
Assert-Case linux (New-Fixture Musoq.Sample '/workspace/src/x.pdb') 'codeview-path'
Assert-Case mac (New-Fixture Musoq.Sample '/Users/example/x.pdb') 'codeview-path'
Assert-Case python (New-Fixture Python.Runtime '/home/example/x.pdb') 'codeview-path'
Assert-Case literal (New-Fixture Musoq.Sample 'x.pdb' 'C:\Users\dev\src\x.cs') 'build-root'
Assert-Case cache (New-Fixture Musoq.Sample 'x.pdb' 'utf8:/home/user/.nuget/packages/test/a.cs') 'build-root'
Assert-Case nested (New-Fixture Musoq.Sample '/_/../workspace/obj/test.pdb') 'codeview-path'
Assert-Case embedded (New-Fixture Musoq.Sample 'x.pdb' -Embedded) 'embedded-symbols'
Assert-Case corrupt ([byte[]](1, 2)) 'unreadable-metadata' 'Musoq.Bad.dll'
Assert-Case standalone ([byte[]](1, 2)) 'standalone-symbols' 'nested/extra.pdb'
Write-Host 'Build path privacy checks passed.'
