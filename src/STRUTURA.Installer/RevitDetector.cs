using Microsoft.Win32;

namespace STRUTURA.Installer;

internal static class RevitDetector
{
    public static string? Find2027()
    {
        string defaultPath = @"C:\Program Files\Autodesk\Revit 2027";
        if (File.Exists(Path.Combine(defaultPath, "RevitAPI.dll"))) return defaultPath;

        foreach (RegistryHive hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using RegistryKey? key = baseKey.OpenSubKey(@"SOFTWARE\Autodesk\Revit\Autodesk Revit 2027");
                    string? path = Convert.ToString(key?.GetValue("InstallationLocation"));
                    if (!string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, "RevitAPI.dll"))) return path;
                }
                catch { }
            }
        }
        return null;
    }
}
