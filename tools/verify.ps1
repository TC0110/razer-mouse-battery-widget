$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    dotnet build tests/RazerWidget.Tests.csproj -c Release
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet run --project tests/RazerWidget.Tests.csproj -c Release --no-build
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
} finally {
    Pop-Location
}
