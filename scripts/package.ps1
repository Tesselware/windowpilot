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
$publishScript = Join-Path $PSScriptRoot 'publish.ps1'
$releaseRoot = Join-Path $projectRoot 'release'
$publishDirectory = Join-Path $releaseRoot "publish\$Runtime"
$stagingDirectory = Join-Path $releaseRoot "staging\WindowPilot-$Version-$Runtime"
$zipPath = Join-Path $releaseRoot "WindowPilot-$Version-$Runtime-portable.zip"
$hashPath = "$zipPath.sha256"

& $publishScript -Configuration $Configuration -Runtime $Runtime -Version $Version -SelfContained:$SelfContained
if ($LASTEXITCODE -ne 0) {
    throw "Publish script failed with exit code $LASTEXITCODE"
}

if (Test-Path -LiteralPath $stagingDirectory) {
    Get-ChildItem -LiteralPath $stagingDirectory -Force | Remove-Item -Recurse -Force
}
else {
    New-Item -ItemType Directory -Force -Path $stagingDirectory | Out-Null
}

Get-ChildItem -LiteralPath $publishDirectory -Force | Copy-Item -Destination $stagingDirectory -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'PRIVACY.md') -Destination $stagingDirectory -Force
$docsDirectory = Join-Path $stagingDirectory 'docs'
New-Item -ItemType Directory -Force -Path $docsDirectory | Out-Null
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'docs') -Filter '*.md' -File | Copy-Item -Destination $docsDirectory -Force
Set-Content -LiteralPath (Join-Path $stagingDirectory 'VERSION.txt') -Value "$Version`n$Runtime`n$Configuration" -Encoding utf8

if (Test-Path -LiteralPath $zipPath) {
    [System.IO.File]::Delete($zipPath)
}
if (Test-Path -LiteralPath $hashPath) {
    [System.IO.File]::Delete($hashPath)
}

Compress-Archive -Path (Join-Path $stagingDirectory '*') -DestinationPath $zipPath -CompressionLevel Optimal
$hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
Set-Content -LiteralPath $hashPath -Value "$hash  $(Split-Path -Leaf $zipPath)" -Encoding ascii

[pscustomobject]@{
    Version = $Version
    Runtime = $Runtime
    PortableZip = $zipPath
    Sha256 = $hash
}
