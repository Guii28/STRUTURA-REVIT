param(
    [string]$RevitInstallDir = "C:\Program Files\Autodesk\Revit 2027",
    [switch]$SkipRestore
)
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Dist = Join-Path $Root "dist"
$ClientDist = Join-Path $Dist "client"
$AdminDist = Join-Path $Dist "admin"
$Payload = Join-Path $Root "src\STRUTURA.Installer\Payload\STRUTURA.PluginPayload.zip"
$LegacyDll = Join-Path $Root "legacy-v2.8.0\bin\Release\net10.0-windows\StruturaTerreno.dll"
$InstallerProject = Join-Path $Root "src\STRUTURA.Installer\STRUTURA.Installer.csproj"
$ManagerProject = Join-Path $Root "src\STRUTURA.LicenseGenerator\STRUTURA.LicenseGenerator.csproj"
$LiveProject = Join-Path $Root "src\STRUTURA.LiveCompliance\STRUTURA.LiveCompliance.csproj"

function Invoke-DotNet {
    param([Parameter(ValueFromRemainingArguments=$true)][string[]]$Args)
    & dotnet @Args
    if ($LASTEXITCODE -ne 0) { throw "dotnet falhou com código ${LASTEXITCODE}: dotnet $($Args -join ' ')" }
}

function Replace-Utf16StringInBinary {
    param([string]$Path, [string]$OldText, [string]$NewText)
    if ($OldText.Length -ne $NewText.Length) { throw "As chaves públicas precisam ter o mesmo comprimento para patch binário seguro." }
    $bytes = [IO.File]::ReadAllBytes($Path)
    $old = [Text.Encoding]::Unicode.GetBytes($OldText)
    $new = [Text.Encoding]::Unicode.GetBytes($NewText)
    $replacements = 0
    for ($i = 0; $i -le $bytes.Length - $old.Length; $i++) {
        $match = $true
        for ($j = 0; $j -lt $old.Length; $j++) { if ($bytes[$i+$j] -ne $old[$j]) { $match = $false; break } }
        if ($match) {
            [Array]::Copy($new, 0, $bytes, $i, $new.Length)
            $replacements++
            $i += $old.Length - 1
        }
    }
    if ($replacements -lt 1) { throw "Chave pública original não encontrada na DLL base. Abortando para não gerar pacote inconsistente." }
    [IO.File]::WriteAllBytes($Path, $bytes)
    Write-Host "Chave pública comercial aplicada ao núcleo do plugin ($replacements ocorrência(s))." -ForegroundColor DarkGray
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw ".NET SDK não encontrado. Instale o SDK compatível com net10.0." }
if (-not (Test-Path (Join-Path $RevitInstallDir "RevitAPI.dll"))) { throw "Revit 2027/RevitAPI.dll não encontrado em $RevitInstallDir" }
if (-not (Test-Path (Join-Path $RevitInstallDir "RevitAPIUI.dll"))) { throw "Revit 2027/RevitAPIUI.dll não encontrado em $RevitInstallDir" }
if (-not (Test-Path $LegacyDll)) { throw "DLL funcional v2.8 não encontrada em $LegacyDll" }

Remove-Item $Dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $ClientDist -Force | Out-Null
New-Item -ItemType Directory -Path $AdminDist -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path -Parent $Payload) -Force | Out-Null
Remove-Item $Payload -Force -ErrorAction SilentlyContinue

if (-not $SkipRestore) {
    Invoke-DotNet restore $InstallerProject
    Invoke-DotNet restore $ManagerProject
    Invoke-DotNet restore $LiveProject
}

# O ZIP v2.8 recebido contém a DLL funcional, mas não todos os fontes usados para gerá-la.
# A v3.0.9 preserva o núcleo funcional v2.8 e usa o complemento para limites dinâmicos e identidade visual do Ribbon.
Invoke-DotNet build $LiveProject -c Release --no-restore "-p:RevitInstallDir=$RevitInstallDir"
$LiveDll = Join-Path $Root "src\STRUTURA.LiveCompliance\bin\Release\net10.0-windows\STRUTURA.LiveCompliance.dll"
if (-not (Test-Path $LiveDll)) { throw "STRUTURA.LiveCompliance.dll não foi gerada." }

$Stage = Join-Path $env:TEMP ("STRUTURA_PLUGIN_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $Stage -Force | Out-Null
try {
    $StagedDll = Join-Path $Stage "StruturaTerreno.dll"
    Copy-Item $LegacyDll $StagedDll -Force
    Copy-Item $LiveDll (Join-Path $Stage "STRUTURA.LiveCompliance.dll") -Force

    $OldPublicKey = "-----BEGIN PUBLIC KEY-----`r`nMFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAELRY+/9ByofKOYnK82/ctys5mq2fE`r`nw8DK3MiThA+BDFtkY1acnSwFa9UGZZBQMEfY/icXWvCHOSX5eAwQPmgC+w==`r`n-----END PUBLIC KEY-----"
    $NewPublicKey = "-----BEGIN PUBLIC KEY-----`r`nMFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE+uSfrgx3jIgEMjjpb8xqfsmloyRX`r`n4YnFaZVhlH2W71toaRJ+voswk/FkXlRvf4nwbJpuvKmB+ZazC+jQZXCKXg==`r`n-----END PUBLIC KEY-----"
    Replace-Utf16StringInBinary -Path $StagedDll -OldText $OldPublicKey -NewText $NewPublicKey

    Compress-Archive -Path (Join-Path $Stage "*") -DestinationPath $Payload -Force
}
finally { Remove-Item $Stage -Recurse -Force -ErrorAction SilentlyContinue }

if (-not (Test-Path $Payload)) { throw "Payload do plugin não foi criado." }

# Defesa contra vazamento da chave privada no payload/installer.
$payloadBytes = [IO.File]::ReadAllBytes($Payload)
$payloadText = [Text.Encoding]::ASCII.GetString($payloadBytes)
if ($payloadText -match "BEGIN EC PRIVATE KEY|BEGIN PRIVATE KEY") { throw "ERRO: chave privada detectada no payload." }

Invoke-DotNet publish $InstallerProject -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true --no-restore
Invoke-DotNet publish $ManagerProject -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true --no-restore

$Setup = Join-Path $Root "src\STRUTURA.Installer\bin\Release\net10.0-windows\win-x64\publish\STRUTURA_Setup.exe"
$Manager = Join-Path $Root "src\STRUTURA.LicenseGenerator\bin\Release\net10.0-windows\win-x64\publish\STRUTURA_LicenseManager.exe"
if (-not (Test-Path $Setup)) { throw "STRUTURA_Setup.exe não foi gerado." }
if (-not (Test-Path $Manager)) { throw "STRUTURA_LicenseManager.exe não foi gerado." }
Copy-Item $Setup (Join-Path $ClientDist "STRUTURA_Setup.exe") -Force
Copy-Item $Manager (Join-Path $AdminDist "STRUTURA_LicenseManager.exe") -Force
Copy-Item (Join-Path $Root "secrets\AdminOnly\STRUTURA_LicenseSigning.private.pem") (Join-Path $AdminDist "ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem") -Force

if ($env:STRUTURA_CODESIGN_PFX -and (Test-Path $env:STRUTURA_CODESIGN_PFX)) {
    $signtool = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($signtool) {
        & $signtool.Source sign /fd SHA256 /f $env:STRUTURA_CODESIGN_PFX /p $env:STRUTURA_CODESIGN_PASSWORD /tr http://timestamp.digicert.com /td SHA256 (Join-Path $ClientDist "STRUTURA_Setup.exe")
        if ($LASTEXITCODE -ne 0) { throw "Falha ao assinar STRUTURA_Setup.exe" }
        & $signtool.Source sign /fd SHA256 /f $env:STRUTURA_CODESIGN_PFX /p $env:STRUTURA_CODESIGN_PASSWORD /tr http://timestamp.digicert.com /td SHA256 (Join-Path $AdminDist "STRUTURA_LicenseManager.exe")
        if ($LASTEXITCODE -ne 0) { throw "Falha ao assinar STRUTURA_LicenseManager.exe" }
    }
}

Get-FileHash (Join-Path $ClientDist "STRUTURA_Setup.exe") -Algorithm SHA256 | Format-List | Out-File (Join-Path $ClientDist "SHA256.txt")
Get-FileHash (Join-Path $AdminDist "STRUTURA_LicenseManager.exe") -Algorithm SHA256 | Format-List | Out-File (Join-Path $AdminDist "SHA256.txt")

& (Join-Path $PSScriptRoot "CHECK_RELEASE.ps1")

Write-Host ""
Write-Host "BUILD STRUTURA v3.0.9 CONCLUÍDO" -ForegroundColor Green
Write-Host "Cliente: $ClientDist\STRUTURA_Setup.exe"
Write-Host "Admin:   $AdminDist\STRUTURA_LicenseManager.exe"
Write-Host "Chave privada: $AdminDist\ADMIN_ONLY_IMPORT_ONCE_PRIVATE_KEY.pem (NUNCA enviar ao cliente)" -ForegroundColor Yellow
