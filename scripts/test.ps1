param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
& "$PSScriptRoot\dotnet.ps1" test (Join-Path $PSScriptRoot "..\PointTaken.sln") -c $Configuration --nologo
