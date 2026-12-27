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
if ($meta.name -cnotmatch '^[A-Za-z0-9_]{1,128}$') { throw "Invalid package name." }
if ([string]::IsNullOrWhiteSpace($meta.description) -or $meta.description.Length -gt 250) {
    throw "Expected a package description of 1 to 250 characters."
}
if (![System.IO.Path]::IsPathRooted($ProjectPath)) { $ProjectPath = Join-Path $repoRoot $ProjectPath }
if (!$NoBuild) { & "$PSScriptRoot\build.ps1" -Configuration $Configuration -ProjectPath $ProjectPath }

$assembly = $meta.name
$dll = Join-Path (Split-Path -Parent $ProjectPath) "bin\$Configuration\netstandard2.1\$assembly.dll"
$identity = [System.Reflection.AssemblyName]::GetAssemblyName($dll)
if ($identity.Name -cne $assembly) { throw "Name mismatch between the DLL and manifest.json." }
$version = $identity.Version.ToString(3)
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
    "CHANGELOG.md" = Join-Path $repoRoot "CHANGELOG.md"
    "icon.png" = Join-Path $repoRoot "icon.png"
}
$utf8 = [System.Text.UTF8Encoding]::new($false, $true)
foreach ($name in 'README.md','CHANGELOG.md') {
    $content = $utf8.GetString([System.IO.File]::ReadAllBytes($files[$name]))
    if ([string]::IsNullOrWhiteSpace($content) -or $content[0] -eq [char]0xFEFF) {
        throw "$name must be non-empty UTF-8 without a BOM."
    }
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
