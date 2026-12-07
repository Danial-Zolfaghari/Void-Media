[CmdletBinding()]
param([switch]$Folder, [switch]$Portable)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PSScriptRoot)
Push-Location $root
try {
    $buildId = [Guid]::NewGuid().ToString('N')
    $staging = Join-Path $root ('.publish-' + $buildId)
    $destination = Join-Path $root 'publish'
    $backup = Join-Path $root ('publish-backup-' + $buildId)
    $fallback = Join-Path $root ('publish-ready-' + $buildId)
    foreach ($buildPath in @($staging,$destination,$backup,$fallback)) {
        if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($buildPath)) -ne $root) {
            throw 'Build path escaped the project directory.'
        }
    }
    $payload = if ($Portable) { $staging } else { Join-Path $staging 'App' }
    if (!$Portable) {
        dotnet publish .\VOID.Audio.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $payload
    } else {
        dotnet publish .\VOID.Audio.csproj -p:PublishProfile=Portable -o $staging
    }
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed; the existing publish folder is unchanged.' }
    if (!(Test-Path -LiteralPath (Join-Path $payload 'VOID.Audio.exe'))) { throw 'Executable missing.' }
    if ($Portable -and (@(Get-ChildItem -LiteralPath $staging -Force).Count -ne 1)) {
        throw 'Expected exactly one EXE; staging kept for inspection.'
    }
    if (!$Portable) {
        $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
        if (!(Test-Path -LiteralPath $csc)) { throw 'Windows .NET Framework C# compiler was not found.' }
        & $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll "/win32icon:$root\Assets\void.ico" "/out:$staging\VOID.Audio.exe" "$root\Packaging\Launcher.cs"
        if ($LASTEXITCODE -ne 0) { throw 'Launcher compilation failed.' }
        $compiler = & "$root\Packaging\Get-InstallerCompiler.ps1"
        & $compiler /Qp "/DPayloadDir=$staging" "$root\Packaging\Setup.iss"
        if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath "$staging\Setup.exe")) { throw 'Setup compilation failed.' }
        if (@(Get-ChildItem -LiteralPath $staging -Force).Count -ne 3) { throw 'Unexpected files in the publish root.' }
    }
    $previousMoved = $false
    if (Test-Path -LiteralPath $destination) {
        try {
            Move-Item -LiteralPath $destination -Destination $backup -ErrorAction Stop
            $previousMoved = $true
        } catch {
            # A running EXE or DLL can lock the old folder. Deliver alongside it.
            Write-Warning ('Could not replace publish: ' + $_.Exception.Message)
            $destination = $fallback
        }
    }
    try {
        Move-Item -LiteralPath $staging -Destination $destination -ErrorAction Stop
    } catch {
        # Restore the old folder if promotion fails after its backup was made.
        if ($previousMoved -and !(Test-Path -LiteralPath (Join-Path $root 'publish'))) {
            Move-Item -LiteralPath $backup -Destination (Join-Path $root 'publish') -ErrorAction Stop
        }
        throw
    }
    Write-Host ('Ready: ' + (Join-Path $destination 'VOID.Audio.exe'))
    if (!$Portable) { Write-Host ('Installer: ' + (Join-Path $destination 'Setup.exe')) }
    if ($Portable) {
        Write-Host 'Single EXE, with .NET and VLC included. Copy only VOID.Audio.exe to distribute.'
        Write-Host 'Library: the current user Music\VOIDMedia folder.'
    }
} finally { Pop-Location }
