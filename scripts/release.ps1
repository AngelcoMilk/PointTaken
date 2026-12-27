param(
    [ValidatePattern('^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$')]
    [string]$Version,
    [string]$OutputZip = ""
)

$ErrorActionPreference = "Stop"
$path = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..\manifest.json")).Path
$original = [System.IO.File]::ReadAllBytes($path)
$changed = $false
try {
    if ($Version) {
        $json = [System.IO.File]::ReadAllText($path)
        $updated = $json -replace '("version_number"\s*:\s*")[^"]+(")', ('${1}' + $Version + '${2}')
        if (($updated | ConvertFrom-Json).version_number -ne $Version) { throw "Cannot set manifest version." }
        if ($updated -cne $json) {
            $changed = $true
            [System.IO.File]::WriteAllText($path, $updated, [System.Text.UTF8Encoding]::new($false))
        }
    }
    # The test project references the production project and inspects its compiled assembly.
    & "$PSScriptRoot\test.ps1" -Configuration Release
    & "$PSScriptRoot\pack.ps1" -Variant release -Configuration Release -NoBuild -OutputZip $OutputZip
} catch {
    if ($changed) { [System.IO.File]::WriteAllBytes($path, $original) }
    throw
}
