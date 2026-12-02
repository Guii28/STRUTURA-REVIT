$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Dist = Join-Path $Root "dist"
$ClientDist = Join-Path $Dist "client"
$AdminDist = Join-Path $Dist "admin"
if (-not (Test-Path (Join-Path $ClientDist "STRUTURA_Setup.exe"))) { throw "Ausente: client\STRUTURA_Setup.exe" }
if (-not (Test-Path (Join-Path $AdminDist "STRUTURA_LicenseManager.exe"))) { throw "Ausente: admin\STRUTURA_LicenseManager.exe" }
$Payload = Join-Path $Root "src\STRUTURA.Installer\Payload\STRUTURA.PluginPayload.zip"
if (-not (Test-Path $Payload)) { throw "Ausente: payload interno do plugin." }
$tempPayload = Join-Path $env:TEMP ("STRUTURA_PAYLOAD_CHECK_" + [guid]::NewGuid().ToString("N"))
Expand-Archive $Payload $tempPayload -Force
try {
    if (-not (Test-Path (Join-Path $tempPayload "StruturaTerreno.dll"))) { throw "Payload sem StruturaTerreno.dll" }
    if (-not (Test-Path (Join-Path $tempPayload "STRUTURA.LiveCompliance.dll"))) { throw "Payload sem STRUTURA.LiveCompliance.dll" }
} finally { Remove-Item $tempPayload -Recurse -Force -ErrorAction SilentlyContinue }

$clientZip = Join-Path $Dist "STRUTURA_Cliente.zip"
if (Test-Path $clientZip) {
    $temp = Join-Path $env:TEMP ("STRUTURA_CHECK_" + [guid]::NewGuid().ToString("N"))
    Expand-Archive $clientZip $temp -Force
    try {
        $bad = Get-ChildItem $temp -Recurse -File | Where-Object { $_.Name -match "private|LicenseManager|\.pem$|\.cs$|\.pdb$" }
        if ($bad) { $bad | ForEach-Object { Write-Host $_.FullName }; throw "Pacote de cliente contém arquivo administrativo/proibido." }
    } finally { Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue }
}
Write-Host "Release verificado." -ForegroundColor Green
