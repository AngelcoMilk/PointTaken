param(
    [ValidateSet("test", "release")]
    [string]$Variant = "test",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$ProjectPath = ".\src\REPO_Active\REPO_Active.csproj",
    [string]$OutputZip = "",
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$manifest = Join-Path $repoRoot "manifest.json"
$meta = Get-Content -LiteralPath $manifest -Encoding UTF8 -Raw | ConvertFrom-Json
if (!$meta.website_url -or !$meta.website_url.StartsWith("https://")) { throw "Invalid website_url" }
if (![System.IO.Path]::IsPathRooted($ProjectPath)) { $ProjectPath = Join-Path $repoRoot $ProjectPath }
if (!$NoBuild) { & "$PSScriptRoot\build.ps1" -Configuration $Configuration -ProjectPath $ProjectPath }

$assembly = [System.IO.Path]::GetFileNameWithoutExtension($ProjectPath)
$dll = Join-Path (Split-Path -Parent $ProjectPath) "bin\$Configuration\netstandard2.1\$assembly.dll"
$version = [System.Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
if ($version -ne $meta.version_number) { throw "Version mismatch between the DLL and manifest.json." }
if ([string]::IsNullOrWhiteSpace($OutputZip)) { $OutputZip = "$($meta.name)_$($Variant)_r2modman.zip" }
if (![System.IO.Path]::IsPathRooted($OutputZip)) { $OutputZip = Join-Path $repoRoot $OutputZip }
if ([System.IO.Path]::GetExtension($OutputZip) -ne ".zip") { throw "OutputZip must end in .zip" }
$directory = Split-Path -Parent $OutputZip
[System.IO.Directory]::CreateDirectory($directory) | Out-Null
$files = [ordered]@{
    "BepInEx/plugins/$assembly/$assembly.dll" = $dll
    "manifest.json" = $manifest
    "README.md" = Join-Path $repoRoot "README.md"
    "icon.png" = Join-Path $repoRoot "icon.png"
}
$bytes = [System.IO.File]::ReadAllBytes($files['README.md'])
if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
    throw "README.md contains a UTF-8 BOM."
}

# Build beside the output, then replace the previous archive only after verifying every entry.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$temp = Join-Path $directory ([System.IO.Path]::GetRandomFileName() + ".zip")
try {
    $archive = [System.IO.Compression.ZipFile]::Open($temp, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($entry in $files.GetEnumerator()) {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.Value, $entry.Key) | Out-Null
        }
    } finally { $archive.Dispose() }

    $archive = [System.IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($archive.Entries.Count -ne $files.Count) { throw "Unexpected ZIP entry count." }
        foreach ($entry in $files.GetEnumerator()) {
            $stream = $archive.GetEntry($entry.Key).Open()
            try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
            finally { $stream.Dispose() }
            if ($hash -ne (Get-FileHash -LiteralPath $entry.Value -Algorithm SHA256).Hash) {
                throw "ZIP verification failed for $($entry.Key)"
            }
        }
    } finally { $archive.Dispose() }
    Move-Item -LiteralPath $temp -Destination $OutputZip -Force
    Write-Host "[PACK] $assembly $version ($Variant) -> $OutputZip"
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
