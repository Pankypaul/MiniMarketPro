@echo off
title Instalar MiniMarket Pro
echo ============================================
echo   Instalador de MiniMarket Pro
echo   (no requiere permisos de administrador)
echo ============================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Instalar.ps1"
if errorlevel 1 (
    echo.
    echo La instalacion no pudo completarse.
    pause
    exit /b 1
)
echo.
pause
