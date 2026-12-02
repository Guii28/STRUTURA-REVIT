using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using STRUTURA.Shared;

namespace STRUTURA.MachineIdentity;

public static class MachineIdentityService
{
    // Mantém exatamente a regra v2.8 para não invalidar Machine IDs existentes.
    public static string GetMachineId()
    {
        string machineGuid = "";
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            machineGuid = Convert.ToString(key?.GetValue("MachineGuid")) ?? "";
        }
        catch { }

        if (string.IsNullOrWhiteSpace(machineGuid))
            machineGuid = Environment.MachineName;

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            ProductInfo.ProductCode + "|" + machineGuid.Trim().ToUpperInvariant()));
        string hex = Convert.ToHexString(hash.AsSpan(0, 10));
        return string.Join("-", Enumerable.Range(0, 5).Select(i => hex.Substring(i * 4, 4)));
    }
}
