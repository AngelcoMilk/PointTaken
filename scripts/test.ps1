param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
& "$PSScriptRoot\dotnet.ps1" test (Join-Path $PSScriptRoot "..\REPO_Active.sln") -c $Configuration --nologo
