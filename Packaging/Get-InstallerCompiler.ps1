# Prepare a portable compiler without changing system settings.
$compiler = Join-Path $PSScriptRoot '..\.tools\InnoSetup7\ISCC.exe'
if (Test-Path -LiteralPath $compiler) { return [IO.Path]::GetFullPath($compiler) }
$cache = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\.tools'))
New-Item -ItemType Directory -Force -Path $cache | Out-Null
$download = Join-Path $cache 'innosetup-7.1.0-x64.exe'
Invoke-WebRequest 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_0/innosetup-7.1.0-x64.exe' -OutFile $download
$signature = Get-AuthenticodeSignature -LiteralPath $download
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Pyrsys B\.V\.') {
    throw 'The Inno Setup download did not have the expected valid publisher signature.'
}
$toolDir = Join-Path $cache 'InnoSetup7'
$process = Start-Process -FilePath $download -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/PORTABLE=1',('/DIR="' + $toolDir + '"')) -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $compiler)) { throw 'Could not prepare the installer compiler.' }
return [IO.Path]::GetFullPath($compiler)
