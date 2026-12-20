<#
.SYNOPSIS
Compila WhatsTab y lo instala para el usuario actual. No necesita permisos de administrador.
#>
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\WhatsTab'
$exe = Join-Path $target 'WhatsTab.exe'
$project = Join-Path $PSScriptRoot '..\WhatsTab\WhatsTab.csproj'
$staging = Join-Path ([IO.Path]::GetTempPath()) "WhatsTab-$([guid]::NewGuid())"

try {
    dotnet publish $project -c Release -r win-x64 --self-contained false -o $staging
    if ($LASTEXITCODE -ne 0) { throw 'No se ha podido compilar WhatsTab.' }

    # Cierra la copia en marcha, sea cual sea, dejando WhatsApp a la vista.
    Start-Process (Join-Path $staging 'WhatsTab.exe') -ArgumentList '--exit' -Wait
    Get-Process WhatsTab -ErrorAction SilentlyContinue | Wait-Process -Timeout 15

    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item (Join-Path $staging '*') $target -Recurse -Force
}
finally {
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
}

$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut(
    (Join-Path ([Environment]::GetFolderPath('Programs')) 'WhatsTab.lnk'))
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $target
$shortcut.Save()

Start-Process $exe
Write-Host "WhatsTab instalado en $target"
