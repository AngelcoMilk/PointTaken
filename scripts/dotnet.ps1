$ErrorActionPreference = "Stop"
$installed = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($installed) {
    $sdk = $installed.Source
} else {
    $sdk = Join-Path $PSScriptRoot "..\..\.tools\dotnet\dotnet.exe"
    if (!(Test-Path -LiteralPath $sdk -PathType Leaf)) {
        throw "Install the .NET SDK or put dotnet on PATH."
    }
}
& $sdk @args
if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed with exit code $LASTEXITCODE" }
