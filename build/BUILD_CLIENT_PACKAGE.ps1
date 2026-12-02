$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Dist = Join-Path $Root "dist"
$ClientDist = Join-Path $Dist "client"
$Client = Join-Path $Root "client-package"
if (-not (Test-Path (Join-Path $ClientDist "STRUTURA_Setup.exe"))) { throw "Execute BUILD_RELEASE.ps1 primeiro." }
Remove-Item $Client -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $Client -Force | Out-Null
Copy-Item (Join-Path $ClientDist "STRUTURA_Setup.exe") $Client
Set-Content -Path (Join-Path $Client "LEIA-ME.txt") -Encoding UTF8 -Value @"
STRUTURA para Autodesk Revit 2027

1. Abra STRUTURA_Setup.exe.
2. Copie o ID da máquina exibido.
3. Envie o ID ao responsável pela licença.
4. Receba seu arquivo .strutura.lic.
5. Selecione a licença no instalador.
6. Clique em Instalar STRUTURA.

O instalador configura o plugin automaticamente.
"@
Compress-Archive -Path (Join-Path $Client "*") -DestinationPath (Join-Path $Dist "STRUTURA_Cliente.zip") -Force
Write-Host "Pacote do cliente criado: $Dist\STRUTURA_Cliente.zip"
