using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using STRUTURA.Shared;

namespace STRUTURA.Licensing;

public static class LicenseCryptography
{
    // Chave original v2.8, mantida somente para validar licenças antigas já emitidas.
    public const string LegacyPublicKeyPem = """
-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAELRY+/9ByofKOYnK82/ctys5mq2fE
w8DK3MiThA+BDFtkY1acnSwFa9UGZZBQMEfY/icXWvCHOSX5eAwQPmgC+w==
-----END PUBLIC KEY-----
""";

    // Nova chave pública comercial. A privada correspondente existe apenas em secrets/AdminOnly.
    public const string CommercialPublicKeyPem = """
-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE+uSfrgx3jIgEMjjpb8xqfsmloyRX
4YnFaZVhlH2W71toaRJ+voswk/FkXlRvf4nwbJpuvKmB+ZazC+jQZXCKXg==
-----END PUBLIC KEY-----
""";

    public static byte[] CanonicalBytes(LicensePayload p)
    {
        string[] features = (p.Features ?? []).Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim()).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        string canonical = string.Join("\n", new[]
        {
            p.ClientId ?? "", p.Customer ?? "", p.MachineId ?? "", p.Product ?? "",
            p.Version ?? "", p.LicenseId ?? "", p.CreatedUtc ?? "", p.StartsUtc ?? "",
            p.ExpiresUtc ?? "", p.Lifetime ? "1" : "0", string.Join(",", features),
            p.OfflineHours.ToString(CultureInfo.InvariantCulture)
        });
        return Encoding.UTF8.GetBytes(canonical);
    }

    public static string Sign(LicensePayload payload, string privateKeyPem)
    {
        using ECDsa key = ECDsa.Create();
        key.ImportFromPem(privateKeyPem);
        return Convert.ToBase64String(key.SignData(CanonicalBytes(payload), HashAlgorithmName.SHA256));
    }

    public static bool Verify(LicensePayload payload, string signatureBase64, string publicKeyPem)
    {
        using ECDsa key = ECDsa.Create();
        key.ImportFromPem(publicKeyPem);
        return key.VerifyData(CanonicalBytes(payload), Convert.FromBase64String(signatureBase64), HashAlgorithmName.SHA256);
    }

    internal static byte[] LegacyCanonicalBytes(LegacyLicensePayload p)
    {
        string canonical = string.Join("\n", new[] { p.Product ?? "", p.LicenseId ?? "", p.Customer ?? "", p.MachineId ?? "", p.IssuedUtc ?? "", p.ExpiresUtc ?? "", p.Features ?? "" });
        return Encoding.UTF8.GetBytes(canonical);
    }

    internal static bool VerifyLegacy(LegacyLicensePayload p, string signatureBase64)
    {
        byte[] data = LegacyCanonicalBytes(p);
        byte[] signature = Convert.FromBase64String(signatureBase64);
        foreach (string publicKey in new[] { LegacyPublicKeyPem, CommercialPublicKeyPem })
        {
            using ECDsa key = ECDsa.Create();
            key.ImportFromPem(publicKey);
            if (key.VerifyData(data, signature, HashAlgorithmName.SHA256)) return true;
        }
        return false;
    }

    public static string SignLegacyCompatible(string product, string licenseId, string customer, string machineId, string issuedUtc, string expiresUtc, string features, string privateKeyPem)
    {
        var payload = new LegacyLicensePayload
        {
            Product = product, LicenseId = licenseId, Customer = customer, MachineId = machineId,
            IssuedUtc = issuedUtc, ExpiresUtc = expiresUtc, Features = features
        };
        using ECDsa key = ECDsa.Create();
        key.ImportFromPem(privateKeyPem);
        return Convert.ToBase64String(key.SignData(LegacyCanonicalBytes(payload), HashAlgorithmName.SHA256));
    }

    public static string Serialize(SignedLicense license) => JsonSerializer.Serialize(license, new JsonSerializerOptions { WriteIndented = true });
}
