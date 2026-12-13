# MiniMarket Pro - Instalador (modo usuario, NO requiere administrador)
# Instala en %LOCALAPPDATA%\Programs\MiniMarketPro y crea accesos directos.

param(
    [switch]$Silencioso
)

$ErrorActionPreference = 'Stop'

$source = Join-Path $PSScriptRoot 'MiniMarketPro-portable'
$target = Join-Path $env:LOCALAPPDATA 'Programs\MiniMarketPro'
$exeName = 'MiniMarketPro.exe'

if (-not (Test-Path $source)) {
    Write-Host "ERROR: no se encuentra la carpeta 'MiniMarketPro-portable' junto a este instalador." -ForegroundColor Red
    exit 1
}

# Cerrar la aplicación si está abierta
Get-Process -Name 'MiniMarketPro' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

Write-Host "Instalando MiniMarket Pro en:" $target
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Path $target -Force | Out-Null
Copy-Item -Path (Join-Path $source '*') -Destination $target -Recurse -Force

$exe = Join-Path $target $exeName
if (-not (Test-Path $exe)) {
    Write-Host "ERROR: no se encontró $exeName en el paquete." -ForegroundColor Red
    exit 1
}

# Accesos directos (escritorio + menú Inicio)
$shell = New-Object -ComObject WScript.Shell

$desktopLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'MiniMarket Pro.lnk'
$lnk = $shell.CreateShortcut($desktopLnk)
$lnk.TargetPath = $exe
$lnk.WorkingDirectory = $target
$lnk.IconLocation = $exe
$lnk.Description = 'Sistema de gestión para minimarkets'
$lnk.Save()

$startDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
if (-not (Test-Path $startDir)) { New-Item -ItemType Directory -Path $startDir -Force | Out-Null }
$startLnk = Join-Path $startDir 'MiniMarket Pro.lnk'
$lnk2 = $shell.CreateShortcut($startLnk)
$lnk2.TargetPath = $exe
$lnk2.WorkingDirectory = $target
$lnk2.IconLocation = $exe
$lnk2.Description = 'Sistema de gestión para minimarkets'
$lnk2.Save()

# Registro en "Agregar o quitar programas" (permite desinstalar desde Windows)
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniMarketPro'
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name 'DisplayName' -Value 'MiniMarket Pro'
Set-ItemProperty -Path $uninstallKey -Name 'DisplayVersion' -Value '1.0.0'
Set-ItemProperty -Path $uninstallKey -Name 'Publisher' -Value 'MiniMarket Pro'
Set-ItemProperty -Path $uninstallKey -Name 'InstallLocation' -Value $target
Set-ItemProperty -Path $uninstallKey -Name 'DisplayIcon' -Value $exe
Set-ItemProperty -Path $uninstallKey -Name 'UninstallString' -Value ('powershell -NoProfile -ExecutionPolicy Bypass -File "{0}" -Silencioso' -f (Join-Path $target 'Desinstalar.ps1'))
Set-ItemProperty -Path $uninstallKey -Name 'QuietUninstallString' -Value ('powershell -NoProfile -ExecutionPolicy Bypass -File "{0}" -Silencioso' -f (Join-Path $target 'Desinstalar.ps1'))
Set-ItemProperty -Path $uninstallKey -Name 'NoModify' -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallKey -Name 'NoRepair' -Value 1 -Type DWord
$sizeMB = [math]::Round(((Get-ChildItem -Path $target -Recurse -File | Measure-Object -Property Length -Sum).Sum / 1MB))
Set-ItemProperty -Path $uninstallKey -Name 'EstimatedSize' -Value $sizeMB -Type DWord

# Copiar el desinstalador dentro de la carpeta instalada
$uninstaller = Join-Path $PSScriptRoot 'Desinstalar.ps1'
if (Test-Path $uninstaller) {
    Copy-Item $uninstaller -Destination (Join-Path $target 'Desinstalar.ps1') -Force
}

if ($Silencioso) {
    Write-Host 'MiniMarket Pro se instaló correctamente.'
} else {
    Write-Host ''
    Write-Host '============================================'
    Write-Host ' MiniMarket Pro se instaló correctamente.'
    Write-Host ' Acceso directo creado en el Escritorio.'
    Write-Host ' Usuario: admin  /  Contraseña: Admin.2026'
    Write-Host '============================================'
    Write-Host ''
}
exit 0