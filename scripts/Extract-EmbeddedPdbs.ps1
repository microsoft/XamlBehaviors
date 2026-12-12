# Extracts the embedded portable PDB of each given assembly into a standalone .pdb file next to it, so the symbol archive can
# index it (the modern projects use DebugType=embedded). The PE debug directory is parsed by hand to run on any PowerShell.
param([Parameter(Mandatory = $true)][string[]]$Path)

$ErrorActionPreference = 'Stop'
$extracted = 0

foreach ($dll in $Path) {
    $bytes = [System.IO.File]::ReadAllBytes($dll)
    $pe = [BitConverter]::ToInt32($bytes, 0x3C)
    $sectionCount = [BitConverter]::ToUInt16($bytes, $pe + 6)
    $optionalSize = [BitConverter]::ToUInt16($bytes, $pe + 20)
    $optional = $pe + 24
    $dataDirectories = if ([BitConverter]::ToUInt16($bytes, $optional) -eq 0x20B) { $optional + 112 } else { $optional + 96 }
    $debugRva = [BitConverter]::ToUInt32($bytes, $dataDirectories + 6 * 8)
    $debugSize = [BitConverter]::ToUInt32($bytes, $dataDirectories + 6 * 8 + 4)

    $debugOffset = $null
    for ($i = 0; $i -lt $sectionCount; $i++) {
        $s = $optional + $optionalSize + 40 * $i
        $virtualSize = [BitConverter]::ToUInt32($bytes, $s + 8)
        $virtualAddress = [BitConverter]::ToUInt32($bytes, $s + 12)
        $rawPointer = [BitConverter]::ToUInt32($bytes, $s + 20)
        if ($debugRva -ge $virtualAddress -and $debugRva -lt $virtualAddress + $virtualSize) {
            $debugOffset = $rawPointer + ($debugRva - $virtualAddress)
        }
    }

    if ($null -eq $debugOffset) { throw "No debug directory in '$dll'." }

    $pdbName = $null
    $pdbBytes = $null
    for ($e = 0; $e -lt [int]($debugSize / 28); $e++) {
        $entry = $debugOffset + 28 * $e
        $type = [BitConverter]::ToUInt32($bytes, $entry + 12)
        $size = [BitConverter]::ToUInt32($bytes, $entry + 16)
        $data = [BitConverter]::ToUInt32($bytes, $entry + 24)

        if ($type -eq 2) {
            # CodeView: 'RSDS', GUID, age, then the null-terminated PDB path
            $pathStart = $data + 24
            $pathEnd = [Array]::IndexOf($bytes, [byte]0, $pathStart)
            $pdbName = [System.IO.Path]::GetFileName([System.Text.Encoding]::UTF8.GetString($bytes, $pathStart, $pathEnd - $pathStart))
        }
        elseif ($type -eq 17) {
            # Embedded portable PDB: 'MPDB', uncompressed size, then the deflate stream
            $uncompressed = [BitConverter]::ToInt32($bytes, $data + 4)
            $input = New-Object System.IO.MemoryStream (, $bytes[($data + 8)..($data + $size - 1)])
            $deflate = New-Object System.IO.Compression.DeflateStream $input, ([System.IO.Compression.CompressionMode]::Decompress)
            $pdbBytes = New-Object byte[] $uncompressed
            $read = 0
            while ($read -lt $uncompressed) {
                $n = $deflate.Read($pdbBytes, $read, $uncompressed - $read)
                if ($n -le 0) { throw "Truncated embedded PDB in '$dll'." }
                $read += $n
            }
        }
    }

    if ($null -eq $pdbBytes) { throw "No embedded PDB in '$dll'." }

    $output = Join-Path (Split-Path $dll -Parent) $pdbName
    [System.IO.File]::WriteAllBytes($output, $pdbBytes)
    Write-Host "Extracted $output ($($pdbBytes.Length) bytes)"
    $extracted++
}

if ($extracted -eq 0) { throw 'No assemblies given.' }
