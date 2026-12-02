@echo off
setlocal EnableExtensions
chcp 65001 >nul
cd /d "%~dp0"

echo ==========================================================
echo   STRUTURA - INSTALADOR REVIT 2027 - v2.8.0
echo   Guilherme Jose Taborda ^| Strutura Marketing ^& Tecnologia
echo ==========================================================
echo.

if not exist "%~dp0StruturaTerreno.dll" (
  echo [ERRO] StruturaTerreno.dll nao foi encontrada neste pacote.
  pause
  exit /b 1
)
if not exist "%~dp0INSTALAR_CORE.ps1" (
  echo [ERRO] INSTALAR_CORE.ps1 nao foi encontrado neste pacote.
  pause
  exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALAR_CORE.ps1" -DllPath "%~dp0StruturaTerreno.dll" -Version "2.8.0" -Mode "Distribuicao"
if errorlevel 1 (
  echo.
  echo [ERRO] Instalacao nao concluida.
  pause
  exit /b 1
)

echo.
echo INSTALADO COM SUCESSO.
echo Abra o Revit 2027 e procure a aba STRUTURA.
echo Para ativar: STRUTURA ^> Licenca.
echo.
pause
