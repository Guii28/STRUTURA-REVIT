@echo off
setlocal EnableExtensions EnableDelayedExpansion
chcp 65001 >nul
cd /d "%~dp0"

echo ==========================================================
echo   STRUTURA - GERADOR DE PACOTE DE DISTRIBUICAO v2.8.0
echo   Guilherme Jose Taborda ^| Strutura Marketing ^& Tecnologia
echo   @strutura.tecnologia ^| 42 998740140
echo ==========================================================
echo.

set "REVIT_DIR=C:\Program Files\Autodesk\Revit 2027"
if not exist "%REVIT_DIR%\RevitAPI.dll" (
  echo [ERRO] Revit 2027 nao foi encontrado em:
  echo %REVIT_DIR%
  pause
  exit /b 1
)

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERRO] SDK .NET nao encontrado. Execute INSTALAR.bat primeiro.
  pause
  exit /b 1
)

dotnet --list-sdks | findstr /R /B "10\." >nul
if errorlevel 1 (
  echo [ERRO] SDK .NET 10 nao encontrado. Execute INSTALAR.bat primeiro.
  pause
  exit /b 1
)

echo [1/5] Compilando em Release...
dotnet build "%~dp0StruturaTerreno.csproj" -c Release -p:RevitInstallDir="%REVIT_DIR%"
if errorlevel 1 (
  echo [ERRO] Falha na compilacao.
  pause
  exit /b 1
)

set "OUT=%~dp0PACOTE_DISTRIBUICAO"
set "BUILD_DIR=%~dp0bin\Release\net10.0-windows"
set "OBF_DIR=%~dp0bin\Release\net10.0-windows\Obfuscated"
set "TOOLS=%~dp0.tools"
if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%"
if exist "%OBF_DIR%" rmdir /s /q "%OBF_DIR%"
mkdir "%OBF_DIR%"

echo [2/5] Aplicando protecao / ofuscacao...
set "USE_DLL=%BUILD_DIR%\StruturaTerreno.dll"
if not exist "%TOOLS%\obfuscar.console.exe" if not exist "%TOOLS%\obfuscar.console" (
  dotnet tool install Obfuscar.GlobalTool --tool-path "%TOOLS%" --version 2.2.50
)
set "OBF_CMD=%TOOLS%\obfuscar.console.exe"
if not exist "%OBF_CMD%" set "OBF_CMD=%TOOLS%\obfuscar.console"
if exist "%OBF_CMD%" (
  echo       Localizando bibliotecas do .NET 10 / Windows Desktop...
  powershell -NoProfile -ExecutionPolicy Bypass -Command ^
    "$ErrorActionPreference='Stop';" ^
    "$dotnet=(Get-Command dotnet).Source;" ^
    "$r=& $dotnet --list-runtimes;" ^
    "$wdLine=$r | Where-Object { $_ -match '^Microsoft\.WindowsDesktop\.App 10\.' } | Select-Object -Last 1;" ^
    "$ncLine=$r | Where-Object { $_ -match '^Microsoft\.NETCore\.App 10\.' } | Select-Object -Last 1;" ^
    "if(-not $wdLine){ throw 'Microsoft.WindowsDesktop.App 10 nao encontrado.' };" ^
    "if(-not $ncLine){ throw 'Microsoft.NETCore.App 10 nao encontrado.' };" ^
    "$wd=[regex]::Match($wdLine,'^Microsoft\.WindowsDesktop\.App\s+([^\s]+)\s+\[(.+)\]$');" ^
    "$nc=[regex]::Match($ncLine,'^Microsoft\.NETCore\.App\s+([^\s]+)\s+\[(.+)\]$');" ^
    "if(-not $wd.Success -or -not $nc.Success){ throw 'Nao foi possivel interpretar os caminhos do runtime .NET 10.' };" ^
    "$wdVer=$wd.Groups[1].Value; $wdBase=$wd.Groups[2].Value;" ^
    "$ncVer=$nc.Groups[1].Value; $ncBase=$nc.Groups[2].Value;" ^
    "$wdShared=Join-Path $wdBase $wdVer; $ncShared=Join-Path $ncBase $ncVer;" ^
    "$dotnetRoot=(Split-Path (Split-Path $ncBase -Parent) -Parent);" ^
    "$wdRef=Join-Path $dotnetRoot ('packs\Microsoft.WindowsDesktop.App.Ref\'+$wdVer+'\ref\net10.0');" ^
    "$ncRef=Join-Path $dotnetRoot ('packs\Microsoft.NETCore.App.Ref\'+$ncVer+'\ref\net10.0');" ^
    "if(-not (Test-Path (Join-Path $wdShared 'System.Windows.Forms.dll'))){ throw ('System.Windows.Forms.dll nao encontrado em '+$wdShared) };" ^
    "if(-not (Test-Path $ncShared)){ throw ('Runtime NETCore nao encontrado: '+$ncShared) };" ^
    "if(-not (Test-Path $wdRef)){ throw ('Reference pack WindowsDesktop nao encontrado: '+$wdRef) };" ^
    "if(-not (Test-Path $ncRef)){ throw ('Reference pack NETCore nao encontrado: '+$ncRef) };" ^
    "$in=(Resolve-Path '%BUILD_DIR%').Path; $out=[IO.Path]::GetFullPath('%OBF_DIR%'); $revit=[IO.Path]::GetFullPath('%REVIT_DIR%');" ^
    "$xml=Get-Content -Raw '%~dp0Obfuscar.template.xml';" ^
    "$esc=[Security.SecurityElement];" ^
    "$xml=$xml.Replace('__INPATH__',$esc::Escape($in)).Replace('__OUTPATH__',$esc::Escape($out)).Replace('__REVIT__',$esc::Escape($revit)).Replace('__WIN_DESKTOP_SHARED__',$esc::Escape($wdShared)).Replace('__NETCORE_SHARED__',$esc::Escape($ncShared)).Replace('__WIN_DESKTOP_REF__',$esc::Escape($wdRef)).Replace('__NETCORE_REF__',$esc::Escape($ncRef));" ^
    "[IO.File]::WriteAllText('%~dp0obfuscar.generated.xml',$xml,(New-Object Text.UTF8Encoding($false)));" ^
    "Write-Host ('      WindowsDesktop: '+$wdShared); Write-Host ('      NETCore: '+$ncShared);"
  if errorlevel 1 (
    echo [ERRO] Nao foi possivel localizar as bibliotecas necessarias do .NET 10 para a ofuscacao.
    pause
    exit /b 1
  )
  "%OBF_CMD%" "%~dp0obfuscar.generated.xml"
  if exist "%OBF_DIR%\StruturaTerreno.dll" (
    set "USE_DLL=%OBF_DIR%\StruturaTerreno.dll"
    echo [OK] DLL ofuscada criada.
  ) else (
    echo [ERRO] Ofuscacao nao foi concluida. Por seguranca, o pacote de cliente NAO sera gerado.
    pause
    exit /b 1
  )
) else (
  echo [ERRO] Obfuscar nao pode ser instalado. Por seguranca, o pacote de cliente NAO sera gerado.
  pause
  exit /b 1
)

copy /Y "%USE_DLL%" "%OUT%\StruturaTerreno.dll" >nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "$h=(Get-FileHash -Algorithm SHA256 '%OUT%\StruturaTerreno.dll').Hash; Set-Content -Encoding ASCII '%OUT%\SHA256_DLL.txt' ('StruturaTerreno.dll SHA256: ' + $h)"
copy /Y "%~dp0LICENCA_DISTRIBUICAO.txt" "%OUT%\LICENCA_DISTRIBUICAO.txt" >nul
copy /Y "%~dp0LEIA-ME_DISTRIBUICAO.txt" "%OUT%\LEIA-ME.txt" >nul

echo [3/5] Criando instalador sem codigo-fonte...
copy /Y "%~dp0INSTALAR_DISTRIBUICAO.bat" "%OUT%\INSTALAR_STRUTURA.bat" >nul
copy /Y "%~dp0INSTALAR_CORE.ps1" "%OUT%\INSTALAR_CORE.ps1" >nul
copy /Y "%~dp0DESINSTALAR_DISTRIBUICAO.bat" "%OUT%\DESINSTALAR_STRUTURA.bat" >nul
copy /Y "%~dp0DESINSTALAR_CORE.ps1" "%OUT%\DESINSTALAR_CORE.ps1" >nul
copy /Y "%~dp0DIAGNOSTICO_STRUTURA.bat" "%OUT%\DIAGNOSTICO_STRUTURA.bat" >nul
copy /Y "%~dp0DIAGNOSTICO_STRUTURA.ps1" "%OUT%\DIAGNOSTICO_STRUTURA.ps1" >nul
copy /Y "%~dp0ABRIR_PASTA_PLUGIN.bat" "%OUT%\ABRIR_PASTA_PLUGIN.bat" >nul
copy /Y "%~dp0OBTER_ID_MAQUINA.bat" "%OUT%\OBTER_ID_MAQUINA.bat" >nul
copy /Y "%~dp0OBTER_ID_MAQUINA.ps1" "%OUT%\OBTER_ID_MAQUINA.ps1" >nul
copy /Y "%~dp0VERSAO.txt" "%OUT%\VERSAO.txt" >nul
copy /Y "%~dp0REFERENCIAS_ZONEAMENTOS_2026.txt" "%OUT%\REFERENCIAS_ZONEAMENTOS_2026.txt" >nul

echo [4/5] Validando seguranca do pacote...
del /q "%OUT%\*.pdb" 2>nul
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$bad=Get-ChildItem -LiteralPath '%OUT%' -Recurse -File | Where-Object { $_.Extension -in '.cs','.csproj','.pdb','.pem' -or $_.Name -match 'private_key|LicenseTool' };" ^
  "if($bad){ $bad | ForEach-Object { Write-Host ('[ERRO] Arquivo proibido no pacote: '+$_.FullName) }; exit 1 }"
if errorlevel 1 (
  echo [ERRO] O pacote contem arquivo que nao pode ser distribuido.
  pause
  exit /b 1
)
if not exist "%OUT%\StruturaTerreno.dll" (
  echo [ERRO] DLL ausente no pacote.
  pause
  exit /b 1
)
if not exist "%OUT%\INSTALAR_CORE.ps1" (
  echo [ERRO] Instalador PowerShell ausente no pacote.
  pause
  exit /b 1
)

set "ZIP=%~dp0StruturaTerreno_Revit2027_v2.8.0_DISTRIBUICAO.zip"
if exist "%ZIP%" del /q "%ZIP%"

echo [5/5] Compactando pacote...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path '%OUT%\*' -DestinationPath '%ZIP%' -Force"
if errorlevel 1 (
  echo [AVISO] O pacote foi criado em %OUT%, mas o ZIP nao pode ser gerado automaticamente.
  pause
  exit /b 0
)

echo.
echo PACOTE DE DISTRIBUICAO CRIADO:
echo %ZIP%
echo.
echo Envie ESTE ZIP para seus clientes/usuarios.
echo Nao envie a pasta de desenvolvimento nem este projeto-fonte.
echo.
echo O pacote so e criado quando a ofuscacao termina com sucesso e nunca inclui codigo-fonte/PDB.
echo Ainda assim, nenhuma DLL .NET e impossivel de analisar.
echo O pacote exige licenca assinada e vinculada ao ID da maquina.
echo O instalador v2.7 grava um manifesto XML validado em %%APPDATA%%\Autodesk\Revit\Addins\2027.
echo A chave privada de emissao NAO e incluida no ZIP de distribuicao.
echo.
pause
