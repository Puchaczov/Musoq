[CmdletBinding()]
param([Parameter(Mandatory)][string] $Directory)

$ErrorActionPreference = 'Stop'
# Inspect the PE type references without loading providers or executing query code.
foreach ($file in Get-ChildItem -LiteralPath $Directory -Filter '*.dll' -File | Sort-Object Name) {
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($file.OpenRead())
    try {
        if (!$pe.HasMetadata) { continue }
        $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $references = foreach ($handle in $md.AssemblyReferences) {
            $md.GetString($md.GetAssemblyReference($handle).Name)
        }
        $types = foreach ($handle in $md.TypeReferences) {
            $type = $md.GetTypeReference($handle)
            $name = $md.GetString($type.Name)
            while ($type.ResolutionScope.Kind -eq 'TypeReference') {
                $parent = [System.Reflection.Metadata.TypeReferenceHandle]$type.ResolutionScope
                $type = $md.GetTypeReference($parent)
                $name = $md.GetString($type.Name) + '+' + $name
            }
            if ($type.ResolutionScope.Kind -ne 'AssemblyReference') { continue }
            $assembly = $md.GetAssemblyReference([System.Reflection.Metadata.AssemblyReferenceHandle]$type.ResolutionScope)
            if ($md.GetString($assembly.Name) -eq 'Musoq.Parser') {
                $md.GetString($type.Namespace) + '.' + $name
            }
        }
        [pscustomobject]@{
            Assembly = $file.Name
            Bytes = $file.Length
            References = @($references | Sort-Object)
            ParserTypes = @($types | Sort-Object -Unique)
        }
    }
    finally { $pe.Dispose() }
}
