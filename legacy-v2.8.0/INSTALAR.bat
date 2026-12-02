@echo off
setlocal EnableExtensions EnableDelayedExpansion
chcp 65001 >nul
cd /d "%~dp0"

echo ==========================================================
echo   STRUTURA - DESENVOLVIMENTO - REVIT 2027 - v2.8.0
echo   Guilherme Jose Taborda ^| Strutura Marketing ^& Tecnologia
echo ==========================================================
echo.

set "REVIT_DIR=C:\Program Files\Autodesk\Revit 2027"
if not exist "%REVIT_DIR%\RevitAPI.dll" (
  echo [ERRO] Revit 2027 nao foi encontrado em:
  echo %REVIT_DIR%
  pause
  exit /b 1
)

tasklist /FI "IMAGENAME eq Revit.exe" 2>NUL | find /I "Revit.exe" >NUL
if not errorlevel 1 (
  echo [ERRO] Feche o Revit 2027 antes de instalar.
  pause
  exit /b 1
)

where dotnet >nul 2>nul
if errorlevel 1 goto INSTALL_DOTNET
dotnet --list-sdks | findstr /R /B "10\." >nul
if errorlevel 1 goto INSTALL_DOTNET
goto BUILD

:INSTALL_DOTNET
echo O SDK .NET 10 e necessario para compilar o plugin.
echo Tentando instalar via winget...
where winget >nul 2>nul
if errorlevel 1 (
  echo [ERRO] winget nao foi encontrado. Instale o SDK .NET 10 e rode novamente.
  pause
  exit /b 1
)
winget install Microsoft.DotNet.SDK.10 --accept-package-agreements --accept-source-agreements
if errorlevel 1 (
  echo [ERRO] Nao foi possivel instalar o SDK .NET 10.
  pause
  exit /b 1
)
set "PATH=%ProgramFiles%\dotnet;%PATH%"

:BUILD
echo [1/4] Limpando build anterior...
dotnet clean "%~dp0StruturaTerreno.csproj" -c Release -p:RevitInstallDir="%REVIT_DIR%" >nul 2>nul

echo [2/4] Compilando especificamente para Revit 2027 / .NET 10...
dotnet build "%~dp0StruturaTerreno.csproj" -c Release -p:RevitInstallDir="%REVIT_DIR%" -p:Deterministic=true
if errorlevel 1 (
  echo.
  echo [ERRO] A compilacao falhou. Copie a mensagem acima se precisar de ajuda.
  pause
  exit /b 1
)

set "DLL=%~dp0bin\Release\net10.0-windows\StruturaTerreno.dll"
if not exist "%DLL%" (
  echo [ERRO] Build terminou sem gerar StruturaTerreno.dll.
  pause
  exit /b 1
)

echo [3/4] Instalando manifesto e DLL...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALAR_CORE.ps1" -DllPath "%DLL%" -Version "2.8.0" -Mode "Desenvolvimento"
if errorlevel 1 (
  pause
  exit /b 1
)

echo [4/4] Ativando licenca do desenvolvedor...
if exist "%~dp0DeveloperLicenseTools\private_key.pem" (
  for /f "usebackq delims=" %%i in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0OBTER_ID_MAQUINA.ps1"`) do set "MID=%%i"
  if not exist "%APPDATA%\STRUTURA\TerrenoRevit2027" mkdir "%APPDATA%\STRUTURA\TerrenoRevit2027"
  dotnet run --project "%~dp0DeveloperLicenseTools\LicenseTool.csproj" -c Release -- sign --customer "Guilherme Jose Taborda - DESENVOLVEDOR" --machine "!MID!" --expires "VITALICIA" --license "STR-OWNER-2027" --output "%APPDATA%\STRUTURA\TerrenoRevit2027\license.strlic"
  if errorlevel 1 echo [AVISO] Plugin instalado, mas a licenca de desenvolvedor nao foi gerada.
)

echo.
echo PRONTO. Abra SOMENTE o Revit 2027.
echo Aba esperada: STRUTURA
pause
