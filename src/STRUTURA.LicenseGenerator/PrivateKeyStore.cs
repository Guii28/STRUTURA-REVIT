using System.Security.Cryptography;
using System.Text;

namespace STRUTURA.LicenseGenerator;

internal static class PrivateKeyStore
{
    private static readonly string DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "STRUTURA", "Admin");
    private static readonly string KeyPath = Path.Combine(DirectoryPath, "signing-key.dpapi");
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("STRUTURA-LicenseSigning-v3");

    public static bool Exists => File.Exists(KeyPath);

    public static void Import(string pemPath)
    {
        string pem = File.ReadAllText(pemPath, Encoding.UTF8);
        using ECDsa test = ECDsa.Create();
        test.ImportFromPem(pem);
        Directory.CreateDirectory(DirectoryPath);
        byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(pem), Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(KeyPath, encrypted);
    }

    public static string Load()
    {
        if (!File.Exists(KeyPath)) throw new InvalidOperationException("Chave privada ainda não foi importada neste usuário do Windows.");
        byte[] encrypted = File.ReadAllBytes(KeyPath);
        byte[] clear = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(clear);
    }
}
