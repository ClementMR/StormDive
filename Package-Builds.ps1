#Requires -Version 7.3
# À lancer après les trois compilations Unity.
$ErrorActionPreference = 'Stop'
$builds = Join-Path $PSScriptRoot 'Battle_Royal_3D/Builds'

function New-GameArchive([string]$name, [string]$source, [string[]]$required) {
    $linux = $name.EndsWith('.tar.gz')
    $root = (Resolve-Path (Join-Path $builds $source)).Path
    $path = Join-Path $builds $name
    $files = Get-ChildItem -LiteralPath $root -File -Recurse | Where-Object {
        $_.FullName -notmatch 'DoNotShip|BackUpThisFolder' -and
        ($source -ne 'Android' -or $_.FullName -eq (Join-Path $root 'STORMDIVE.apk'))
    }
    $entries = @{}
    foreach ($file in $files) {
        $key = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\','/')
        $entries[$key] = $file.FullName
    }
    foreach ($key in $required) {
        if (!$entries.ContainsKey($key)) { throw "Fichier absent dans $source : $key" }
    }
    $temp = "$path.partial"
    if ($linux) {
        $stream = [IO.File]::Create($temp)
        $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionLevel]::Optimal)
        $tar = [System.Formats.Tar.TarWriter]::new($gzip)
        try {
            foreach ($key in ($entries.Keys | Sort-Object)) {
                $entry = [System.Formats.Tar.PaxTarEntry]::new(
                    [System.Formats.Tar.TarEntryType]::RegularFile, "STORMDIVE/$key")
                $entry.Mode = if ($key -match '\.(x86_64|so)$') { 493 } else { 420 } # 0755 / 0644
                $entry.DataStream = [IO.File]::OpenRead($entries[$key])
                try { $tar.WriteEntry($entry) } finally { $entry.DataStream.Dispose() }
            }
        } finally { $tar.Dispose(); $gzip.Dispose(); $stream.Dispose() }
    } else {
        $stream = [IO.File]::Create($temp)
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($key in ($entries.Keys | Sort-Object)) {
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $entries[$key], $key) | Out-Null
            }
        } finally { $zip.Dispose(); $stream.Dispose() }
    }

    # Contrôler chaque fichier avant de remplacer l’archive précédente.
    function Test-GameFile($key, $data) {
        if (!$entries.ContainsKey($key)) { throw "Entrée inattendue : $key" }
        $bytes = if ($null -eq $data) { [Security.Cryptography.SHA256]::HashData([byte[]]@()) }
                 else { [Security.Cryptography.SHA256]::HashData($data) }
        if ([Convert]::ToHexString($bytes) -ne (Get-FileHash -LiteralPath $entries[$key]).Hash) {
            throw "Contenu incorrect : $key"
        }
        $entries.Remove($key)
    }
    if ($linux) {
        $stream = [IO.File]::OpenRead($temp)
        $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionMode]::Decompress)
        $reader = [System.Formats.Tar.TarReader]::new($gzip)
        try {
            while ($entry = $reader.GetNextEntry()) {
                if (!$entry.Name.StartsWith('STORMDIVE/')) { throw $entry.Name }
                if ($entry.Name.EndsWith('.x86_64') -and [int]$entry.Mode -ne 493) { throw 'Permission Linux incorrecte' }
                Test-GameFile $entry.Name.Substring('STORMDIVE/'.Length) $entry.DataStream
            }
        } finally { $reader.Dispose(); $gzip.Dispose(); $stream.Dispose() }
    } else {
        $zip = [IO.Compression.ZipFile]::OpenRead($temp)
        try {
            foreach ($item in $zip.Entries) {
                $data = $item.Open()
                try { Test-GameFile $item.FullName $data } finally { $data.Dispose() }
            }
        } finally { $zip.Dispose() }
    }
    if ($entries.Count) { throw "Archive incomplète : $name" }
    [IO.File]::Move($temp, $path, $true)
    Write-Host "$name — $($files.Count) fichiers vérifiés"
    (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() + "  $name"
}

$hashes = @(
    New-GameArchive 'STORMDIVE-Android-arm64.zip' 'Android' @('STORMDIVE.apk')
    New-GameArchive 'STORMDIVE-Linux-x86_64.tar.gz' 'Linux/STORMDIVE' @(
        'STORMDIVE.x86_64','UnityPlayer.so','STORMDIVE_Data/Managed/Sillage.dll','DejaVu-LICENSE.txt')
    New-GameArchive 'STORMDIVE-Win64.zip' 'Windows/STORMDIVE' @(
        'STORMDIVE.exe','UnityPlayer.dll','STORMDIVE_Data/Managed/Sillage.dll')
)
$hashes | Set-Content -LiteralPath (Join-Path $builds 'SHA256SUMS.txt') -Encoding ascii
