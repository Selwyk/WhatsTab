<#
.SYNOPSIS
Desinstala WhatsTab del usuario actual. Conserva la configuración de %APPDATA%\WhatsTab.
#>
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\WhatsTab'
$exe = Join-Path $target 'WhatsTab.exe'
$explorer = 'HKCU:\Software\Microsoft\Windows\CurrentVersion'

if (Test-Path $exe) {
    Start-Process $exe -ArgumentList '--exit' -Wait
    Get-Process WhatsTab -ErrorAction SilentlyContinue | Wait-Process -Timeout 15
}

# Solo se quita la entrada de inicio si es la de esta instalación.
$run = Get-ItemProperty "$explorer\Run" -Name WhatsTab -ErrorAction SilentlyContinue
if ($run -and $run.WhatsTab -eq "`"$exe`"") {
    Remove-ItemProperty "$explorer\Run" -Name WhatsTab
    Remove-ItemProperty "$explorer\Explorer\StartupApproved\Run" -Name WhatsTab -ErrorAction SilentlyContinue
}

$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'WhatsTab.lnk'
if (Test-Path $shortcut) { Remove-Item $shortcut }
if (Test-Path $exe) { Remove-Item $target -Recurse -Force }
Write-Host 'WhatsTab desinstalado. La configuración sigue en %APPDATA%\WhatsTab.'
