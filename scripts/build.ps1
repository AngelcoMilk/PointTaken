param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$ProjectPath = (Join-Path $PSScriptRoot "..\src\REPO_Active\REPO_Active.csproj")
)

$ErrorActionPreference = "Stop"
& "$PSScriptRoot\dotnet.ps1" build $ProjectPath -c $Configuration --nologo
