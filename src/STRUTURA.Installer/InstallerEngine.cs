using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.Win32;
using STRUTURA.Shared;

namespace STRUTURA.Installer;

internal static class InstallerEngine
{
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\STRUTURA-Revit2027";
    private static string AddinRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Revit", "Addins", ProductInfo.RevitYear);
    private static string ManifestPath => Path.Combine(AddinRoot, "StruturaTerreno.addin");
    private static string InstalledSetupPath => Path.Combine(ProductInfo.ProductDataDirectory, "STRUTURA_Setup.exe");

    public static void Install(string revitPath)
    {
        if (!File.Exists(Path.Combine(revitPath, "RevitAPI.dll"))) throw new InvalidOperationException("Revit 2027 não foi encontrado.");
        if (System.Diagnostics.Process.GetProcessesByName("Revit").Length > 0) throw new InvalidOperationException("Feche o Revit antes de instalar.");

        Directory.CreateDirectory(AddinRoot);
        string stage = Path.Combine(Path.GetTempPath(), "strutura-stage-" + Guid.NewGuid().ToString("N"));
        string backup = ProductInfo.PluginDirectory + ".backup";
        string? oldManifest = File.Exists(ManifestPath) ? File.ReadAllText(ManifestPath, Encoding.UTF8) : null;
        try
        {
            ExtractPayload(stage);
            string stagedDll = Path.Combine(stage, "StruturaTerreno.dll");
            if (!File.Exists(stagedDll)) throw new InvalidOperationException("O pacote interno não contém StruturaTerreno.dll.");

            TryDeleteDirectory(backup);
            if (Directory.Exists(ProductInfo.PluginDirectory)) Directory.Move(ProductInfo.PluginDirectory, backup);
            Directory.Move(stage, ProductInfo.PluginDirectory);

            string pluginDll = Path.Combine(ProductInfo.PluginDirectory, "StruturaTerreno.dll");
            string liveDll = Path.Combine(ProductInfo.PluginDirectory, "STRUTURA.LiveCompliance.dll");
            if (!File.Exists(liveDll)) throw new InvalidOperationException("O pacote interno não contém STRUTURA.LiveCompliance.dll.");
            WriteManifest(pluginDll, liveDll);
            TryDeleteDirectory(backup);
        }
        catch
        {
            TryDeleteDirectory(stage);
            TryDeleteDirectory(ProductInfo.PluginDirectory);
            if (Directory.Exists(backup)) Directory.Move(backup, ProductInfo.PluginDirectory);
            if (oldManifest != null) File.WriteAllText(ManifestPath, oldManifest, new UTF8Encoding(false));
            else TryDeleteFile(ManifestPath);
            throw;
        }

        Directory.CreateDirectory(ProductInfo.ProductDataDirectory);
        string? currentExe = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(currentExe) && File.Exists(currentExe) && !string.Equals(currentExe, InstalledSetupPath, StringComparison.OrdinalIgnoreCase))
            File.Copy(currentExe, InstalledSetupPath, true);

        var state = new { Version = ProductInfo.ProductVersion, RevitPath = revitPath, InstalledUtc = DateTimeOffset.UtcNow, PluginDll = Path.Combine(ProductInfo.PluginDirectory, "StruturaTerreno.dll") };
        File.WriteAllText(ProductInfo.InstallStatePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
        RegisterUninstall();
    }

    public static void Uninstall()
    {
        if (System.Diagnostics.Process.GetProcessesByName("Revit").Length > 0) throw new InvalidOperationException("Feche o Revit antes de desinstalar.");
        TryDeleteFile(ManifestPath);
        TryDeleteDirectory(ProductInfo.PluginDirectory);
        TryDeleteFile(ProductInfo.InstallStatePath);
        using RegistryKey baseKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
        try { baseKey.DeleteSubKeyTree("STRUTURA-Revit2027", false); } catch { }
        // Não remove a licença em %APPDATA% por padrão, conforme requisito de reinstalação.
    }

    public static void ScheduleSelfDelete()
    {
        string? exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return;
        if (!string.Equals(exe, InstalledSetupPath, StringComparison.OrdinalIgnoreCase)) return;
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c ping 127.0.0.1 -n 3 > nul & del /f /q \"{exe}\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
        };
        try { System.Diagnostics.Process.Start(psi); } catch { }
    }

    private static void ExtractPayload(string destination)
    {
        Assembly asm = Assembly.GetExecutingAssembly();
        using Stream? source = asm.GetManifestResourceStream("STRUTURA.PluginPayload.zip");
        if (source == null) throw new InvalidOperationException("Payload do plugin não foi incorporado. Execute build\\BUILD_RELEASE.ps1.");
        string tempZip = Path.Combine(Path.GetTempPath(), "strutura-plugin-" + Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            using (var file = File.Create(tempZip)) source.CopyTo(file);
            if (Directory.Exists(destination)) Directory.Delete(destination, true);
            Directory.CreateDirectory(destination);
            ZipFile.ExtractToDirectory(tempZip, destination, true);
        }
        finally { TryDeleteFile(tempZip); }
    }

    private static void WriteManifest(string pluginDll, string liveDll)
    {
        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
        using var writer = XmlWriter.Create(ManifestPath, settings);
        writer.WriteStartDocument();
        writer.WriteStartElement("RevitAddIns");
        WriteApplication(writer, "STRUTURA Terreno", pluginDll, ProductInfo.AddInId, ProductInfo.FullClassName);
        WriteApplication(writer, "STRUTURA Live Compliance", liveDll, ProductInfo.LiveComplianceAddInId, ProductInfo.LiveComplianceFullClassName);
        writer.WriteEndElement();
        writer.WriteEndDocument();
    }

    private static void WriteApplication(XmlWriter writer, string name, string assembly, string addInId, string fullClassName)
    {
        writer.WriteStartElement("AddIn");
        writer.WriteAttributeString("Type", "Application");
        writer.WriteElementString("Name", name);
        writer.WriteElementString("Assembly", assembly);
        writer.WriteElementString("AddInId", addInId);
        writer.WriteElementString("FullClassName", fullClassName);
        writer.WriteElementString("VendorId", ProductInfo.VendorId);
        writer.WriteElementString("VendorDescription", ProductInfo.VendorDescription);
        writer.WriteEndElement();
    }

    private static void RegisterUninstall()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKey);
        key.SetValue("DisplayName", ProductInfo.ProductName);
        key.SetValue("DisplayVersion", ProductInfo.ProductVersion);
        key.SetValue("Publisher", "STRUTURA");
        key.SetValue("InstallLocation", ProductInfo.ProductDataDirectory);
        key.SetValue("UninstallString", $"\"{InstalledSetupPath}\" /uninstall");
        key.SetValue("QuietUninstallString", $"\"{InstalledSetupPath}\" /uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void TryDeleteFile(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
    private static void TryDeleteDirectory(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }
}
