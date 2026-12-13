# MiniMarket Pro - Desinstalador (modo usuario)
# Elimina el programa y sus accesos directos.
# NO elimina la base de datos (tus ventas e inventario quedan a salvo).

param(
    [switch]$Silencioso,
    [switch]$BorrarDatos
)

$ErrorActionPreference = 'Stop'

$target = Join-Path $env:LOCALAPPDATA 'Programs\MiniMarketPro'
$exe = Join-Path $target 'MiniMarketPro.exe'

# Cerrar la aplicación
Get-Process -Name 'MiniMarketPro' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

# Quitar accesos directos
$shell = New-Object -ComObject WScript.Shell
$shortcuts = @(
    (Join-Path ([Environment]::GetFolderPath('Desktop')) 'MiniMarket Pro.lnk'),
    (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\MiniMarket Pro.lnk')
)
foreach ($lnk in $shortcuts) {
    if (Test-Path $lnk) { Remove-Item $lnk -Force }
}

# Quitar programa
if (Test-Path $target) { Remove-Item $target -Recurse -Force }

# Quitar registro de desinstalación
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniMarketPro'
if (Test-Path $uninstallKey) { Remove-Item $uninstallKey -Recurse -Force }

# Base de datos: conservar por defecto (datos del negocio)
$dataFolder = Join-Path $env:LOCALAPPDATA 'MiniMarketPro'
if ($BorrarDatos -and (Test-Path $dataFolder)) {
    Remove-Item $dataFolder -Recurse -Force
}

if (-not $Silencioso) {
    Write-Host ''
    Write-Host 'MiniMarket Pro fue desinstalado.'
    if (-not $BorrarDatos) {
        Write-Host "Tus datos se conservaron en: $dataFolder"
    } else {
        Write-Host 'Los datos (inventario y ventas) fueron eliminados.'
    }
    Write-Host ''
}
exit 0