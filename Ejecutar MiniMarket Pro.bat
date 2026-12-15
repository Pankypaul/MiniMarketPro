@echo off
setlocal
title MiniMarket Pro
cd /d "%~dp0"

set "EXE=%~dp0Distribucion\MiniMarketPro-portable\MiniMarketPro.exe"
if exist "%EXE%" goto run

echo.
echo  =====================================================
echo   MiniMarket Pro - primera ejecucion
echo  =====================================================
echo.
echo  No se encontro la version portable en este equipo.
echo  (El repositorio incluye el codigo; el ejecutable se descarga aparte.)
echo.
echo  Descargando la version lista para usar desde GitHub...
echo  Esto solo ocurre una vez.
echo.

set "ZIP=%~dp0Distribucion\MiniMarketPro-1.0-win64-portable.zip"
set "URL=https://github.com/Pankypaul/MiniMarketPro/releases/latest/download/MiniMarketPro-1.0-win64-portable.zip"

if not exist "%~dp0Distribucion" mkdir "%~dp0Distribucion"

powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $ProgressPreference='SilentlyContinue'; Write-Host 'Descargando...'; Invoke-WebRequest -Uri '%URL%' -OutFile '%ZIP%' -UseBasicParsing; Write-Host 'Extrayendo...'; Expand-Archive -Path '%ZIP%' -DestinationPath '%~dp0Distribucion' -Force; Remove-Item '%ZIP%' -Force; Write-Host 'Listo.'"

if exist "%EXE%" goto run

echo.
echo  No se pudo descargar automaticamente.
echo  Descarga manualmente la version lista para usar aqui:
echo    https://github.com/Pankypaul/MiniMarketPro/releases/latest
echo.
echo  (Descarga el ZIP, extraelo y abre MiniMarketPro.exe)
echo.
start "" "https://github.com/Pankypaul/MiniMarketPro/releases/latest"
pause
exit /b 1

:run
start "" "%EXE%"
exit /b 0
