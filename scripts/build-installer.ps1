[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$Version = '0.1.0',
    [switch]$SelfContained,
    [switch]$SkipPackage
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$packageScript = Join-Path $PSScriptRoot 'package.ps1'
$issScript = Join-Path $projectRoot 'installer\WindowPilot.iss'

if (-not $SkipPackage) {
    & $packageScript -Configuration $Configuration -Runtime $Runtime -Version $Version -SelfContained:$SelfContained
    if ($LASTEXITCODE -ne 0) {
        throw "Package script failed with exit code $LASTEXITCODE"
    }
}

$compilerCandidates = @(@(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue)
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique)

if (-not (Test-Path -LiteralPath $issScript)) {
    throw "Installer source was not found at $issScript"
}

if ($compilerCandidates.Count -eq 0) {
    Write-Warning 'Inno Setup compiler was not found. The portable ZIP is ready and installer/WindowPilot.iss remains available.'
    exit 0
}

$compiler = $compilerCandidates[0]
Write-Host "Building installer with $compiler"
& $compiler "/DMyAppVersion=$Version" $issScript
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}
Write-Host 'Installer build completed.'
