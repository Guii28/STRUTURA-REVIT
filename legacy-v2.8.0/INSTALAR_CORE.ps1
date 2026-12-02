param(
    [Parameter(Mandatory=$true)][string]$DllPath,
    [string]$Version = "2.8.0",
    [string]$Mode = "Distribuicao"
)

$ErrorActionPreference = "Stop"
$ProductName = "STRUTURA Terreno"
$AddInId = "8D5F10CF-7CA2-4D31-9E56-A7EE6BB9578C"
$FullClassName = "StruturaTerreno.App"
$RevitDir = "C:\Program Files\Autodesk\Revit 2027"
$AddinRoot = Join-Path $env:APPDATA "Autodesk\Revit\Addins\2027"
$PluginDir = Join-Path $env:LOCALAPPDATA "STRUTURA\Revit2027\Plugin"
$ManifestPath = Join-Path $AddinRoot "StruturaTerreno.addin"
$TargetDll = Join-Path $PluginDir "StruturaTerreno.dll"
$LogDir = Join-Path $env:LOCALAPPDATA "STRUTURA\Revit2027"
$LogPath = Join-Path $LogDir "install.log"

function Ensure-Dir([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { New-Item -ItemType Directory -Path $Path -Force | Out-Null }
}
function Log([string]$Message) {
    Ensure-Dir $LogDir
    $line = "{0:u} {1}" -f (Get-Date), $Message
    Add-Content -LiteralPath $LogPath -Value $line -Encoding UTF8
    Write-Host $Message
}
function Remove-Legacy([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    try {
        Remove-Item -LiteralPath $Path -Recurse -Force -ErrorAction Stop
        Log "Removido legado: $Path"
    } catch {
        Log "Aviso: nao foi possivel remover legado: $Path ($($_.Exception.Message))"
    }
}

try {
    Log "==== Instalacao STRUTURA v$Version / Revit 2027 / modo $Mode ===="

    if (-not (Test-Path -LiteralPath (Join-Path $RevitDir "RevitAPI.dll"))) {
        throw "Revit 2027 nao foi encontrado em '$RevitDir'. Esta versao do plugin aceita SOMENTE Revit 2027."
    }

    $running = Get-Process -Name Revit -ErrorAction SilentlyContinue
    if ($running) { throw "O Revit esta aberto. Feche TODAS as janelas do Revit 2027 e execute o instalador novamente." }

    $DllPath = [IO.Path]::GetFullPath($DllPath)
    if (-not (Test-Path -LiteralPath $DllPath)) { throw "DLL nao encontrada: $DllPath" }

    Ensure-Dir $AddinRoot
    Ensure-Dir $PluginDir

    # Remove apenas copias antigas do proprio STRUTURA. Nao toca em outros plugins.
    Remove-Legacy (Join-Path $AddinRoot "StruturaTerreno")
    if (Test-Path -LiteralPath $ManifestPath) { Remove-Item -LiteralPath $ManifestPath -Force }
    Remove-Legacy (Join-Path $env:PROGRAMDATA "Autodesk\Revit\Addins\2027\StruturaTerreno")
    Remove-Legacy (Join-Path $env:PROGRAMDATA "Autodesk\Revit\Addins\2027\StruturaTerreno.addin")
    Remove-Legacy "C:\Program Files\Autodesk\Revit\Addins\2027\StruturaTerreno"
    Remove-Legacy "C:\Program Files\Autodesk\Revit\Addins\2027\StruturaTerreno.addin"

    try { Unblock-File -LiteralPath $DllPath -ErrorAction SilentlyContinue } catch {}
    Copy-Item -LiteralPath $DllPath -Destination $TargetDll -Force
    try { Unblock-File -LiteralPath $TargetDll -ErrorAction SilentlyContinue } catch {}

    # Gera XML por API, evitando manifestos invalidos por caracteres como '&'.
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $writer = [System.Xml.XmlWriter]::Create($ManifestPath, $settings)
    try {
        $writer.WriteStartDocument()
        $writer.WriteStartElement("RevitAddIns")
        $writer.WriteStartElement("AddIn")
        $writer.WriteAttributeString("Type", "Application")
        $writer.WriteElementString("Name", $ProductName)
        $writer.WriteElementString("Assembly", $TargetDll)
        $writer.WriteElementString("AddInId", $AddInId)
        $writer.WriteElementString("FullClassName", $FullClassName)
        $writer.WriteElementString("VendorId", "STR0")
        $writer.WriteElementString("VendorDescription", "STRUTURA - Guilherme Jose Taborda")
        $writer.WriteEndElement()
        $writer.WriteEndElement()
        $writer.WriteEndDocument()
    } finally {
        $writer.Dispose()
    }

    # Valida o manifesto antes de declarar sucesso.
    [xml]$manifestXml = Get-Content -LiteralPath $ManifestPath -Raw
    $node = $manifestXml.RevitAddIns.AddIn
    if ($null -eq $node) { throw "Manifesto .addin foi criado, mas nao possui o no AddIn." }
    if ([string]$node.FullClassName -ne $FullClassName) { throw "FullClassName incorreto no manifesto." }
    if ([string]$node.Assembly -ne $TargetDll) { throw "Caminho da DLL incorreto no manifesto." }
    if (-not (Test-Path -LiteralPath $TargetDll)) { throw "A DLL nao existe no caminho registrado no manifesto." }

    $hash = (Get-FileHash -LiteralPath $TargetDll -Algorithm SHA256).Hash
    Set-Content -LiteralPath (Join-Path $PluginDir "VERSION.txt") -Encoding UTF8 -Value @(
        "STRUTURA Terreno v$Version",
        "Revit: 2027",
        "Instalado: $((Get-Date).ToString('yyyy-MM-dd HH:mm:ss'))",
        "SHA256: $hash"
    )

    Log "OK - DLL: $TargetDll"
    Log "OK - Manifesto: $ManifestPath"
    Log "OK - FullClassName: $FullClassName"
    Log "OK - SHA256: $hash"
    Log "Instalacao concluida. Abra o Revit 2027 e procure a aba STRUTURA."
    Write-Host ""
    Write-Host "IMPORTANTE: se o Revit perguntar se deseja carregar o complemento, escolha CARREGAR SEMPRE." -ForegroundColor Yellow
    exit 0
}
catch {
    Log "ERRO - $($_.Exception.Message)"
    Write-Host ""
    Write-Host "INSTALACAO NAO CONCLUIDA: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Log: $LogPath"
    exit 1
}
