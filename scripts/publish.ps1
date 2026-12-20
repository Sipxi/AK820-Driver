# Builds artifacts/publish/win-x64/AK820ProDriver.exe: a single self-contained executable.
$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$publishDirectory = Join-Path $repositoryRoot 'artifacts/publish/win-x64'
if (Test-Path $publishDirectory) { Remove-Item $publishDirectory -Recurse -Force }
dotnet publish (Join-Path $repositoryRoot 'src/Ak820Driver.App/Ak820Driver.App.csproj') -p:PublishProfile=win-x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-ChildItem $publishDirectory | Select-Object Name, Length
