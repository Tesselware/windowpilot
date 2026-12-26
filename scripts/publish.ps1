[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$Version = '0.1.0',
    [switch]$SelfContained
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $projectRoot 'src\WindowPilot.App\WindowPilot.App.csproj'
$publishRoot = Join-Path $projectRoot 'release\publish'
$publishDirectory = Join-Path $publishRoot $Runtime

if (-not (Test-Path -LiteralPath $project)) {
    throw "WindowPilot project was not found at $project"
}

New-Item -ItemType Directory -Force -Path $publishRoot | Out-Null
if (Test-Path -LiteralPath $publishDirectory) {
    Get-ChildItem -LiteralPath $publishDirectory -Force | Remove-Item -Recurse -Force
}
else {
    New-Item -ItemType Directory -Force -Path $publishDirectory | Out-Null
}

$selfContainedValue = if ($SelfContained) { 'true' } else { 'false' }
Write-Host "Publishing WindowPilot $Version for $Runtime ($Configuration, self-contained=$selfContainedValue)"

& dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained $selfContainedValue `
    --output $publishDirectory `
    -p:Version=$Version `
    -p:AssemblyVersion=$Version.0 `
    -p:FileVersion=$Version.0 `
    -p:InformationalVersion=$Version `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=false

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$executable = Join-Path $publishDirectory 'WindowPilot.exe'
if (-not (Test-Path -LiteralPath $executable)) {
    throw "Publish completed without $executable"
}

[pscustomobject]@{
    Version = $Version
    Runtime = $Runtime
    Configuration = $Configuration
    SelfContained = [bool]$SelfContained
    Output = $publishDirectory
    Executable = $executable
}
