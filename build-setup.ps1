[CmdletBinding()]
param(
    [string]$PayloadPath
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
$scriptPath = Join-Path $root 'Packaging\Setup.iss'
$compilerScript = Join-Path $root 'Packaging\Get-InstallerCompiler.ps1'

if ([string]::IsNullOrWhiteSpace($PayloadPath)) {
    # build.ps1 may keep a previous publish folder when the app is still running.
    # Prefer the newest ready build if one exists, otherwise use publish.
    $ready = @(Get-ChildItem -LiteralPath $root -Directory -Filter 'publish-ready-*' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTimeUtc -Descending)
    $candidate = if ($ready.Count -gt 0) { $ready[0].FullName } else { Join-Path $root 'publish' }
} else {
    $candidate = $PayloadPath
    if (![IO.Path]::IsPathRooted($candidate)) { $candidate = Join-Path $root $candidate }
}

$payload = [IO.Path]::GetFullPath($candidate)
if (!(Test-Path -LiteralPath $payload -PathType Container) -or
    !(Test-Path -LiteralPath (Join-Path $payload 'VOID.Audio.exe') -PathType Leaf)) {
    Write-Host 'No built application payload found. Running build.ps1 first...'
    & (Join-Path $root 'build.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }

    $ready = @(Get-ChildItem -LiteralPath $root -Directory -Filter 'publish-ready-*' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTimeUtc -Descending)
    $payload = if ($ready.Count -gt 0) { $ready[0].FullName } else { Join-Path $root 'publish' }
    $payload = [IO.Path]::GetFullPath($payload)
}

$appFolder = Join-Path $payload 'App'
if (!(Test-Path -LiteralPath $appFolder -PathType Container) -or
    !(Test-Path -LiteralPath (Join-Path $appFolder 'VOID.Audio.dll') -PathType Leaf)) {
    throw "The selected payload does not contain the packaged App folder: $payload"
}

$compiler = & $compilerScript
if ([string]::IsNullOrWhiteSpace($compiler)) {
    throw 'Could not locate or install the Inno Setup compiler.'
}

Write-Host "Compiling Setup.exe from: $payload"
& $compiler /Qp "/DPayloadDir=$payload" $scriptPath
if ($LASTEXITCODE -ne 0) { throw 'Setup compilation failed.' }

$setup = Join-Path $payload 'Setup.exe'
if (!(Test-Path -LiteralPath $setup -PathType Leaf)) { throw 'Setup.exe was not created.' }
Write-Host "Installer ready: $setup"
