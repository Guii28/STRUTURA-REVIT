using System.Text;
using System.Text.Json;
using STRUTURA.MachineIdentity;
using STRUTURA.Shared;

namespace STRUTURA.Licensing;

public static class LicenseService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    public static LicenseStatus CheckInstalled() => CheckFile(ProductInfo.LicensePath);

    public static LicenseStatus CheckFile(string path)
    {
        if (!File.Exists(path)) return Invalid("Licença não encontrada.");
        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("SchemaVersion", out _))
                return ValidateV2(JsonSerializer.Deserialize<SignedLicense>(json, JsonOptions));
            return ValidateLegacy(JsonSerializer.Deserialize<LegacySignedLicense>(json, JsonOptions));
        }
        catch (Exception ex)
        {
            return Invalid("Não foi possível validar a licença: " + ex.Message);
        }
    }

    public static bool InstallLicense(string sourcePath, out string message)
    {
        LicenseStatus candidate = CheckFile(sourcePath);
        if (!candidate.Valid) { message = candidate.Message; return false; }
        Directory.CreateDirectory(ProductInfo.LicenseDirectory);
        string temp = ProductInfo.LicensePath + ".tmp";
        File.Copy(sourcePath, temp, true);
        File.Move(temp, ProductInfo.LicensePath, true);
        message = $"Licença ativada para {candidate.Payload?.Customer ?? "cliente"}.";
        return true;
    }

    public static string Describe(LicenseStatus status)
    {
        if (!status.Valid || status.Payload == null) return status.Message;
        string validity = status.Payload.Lifetime || string.IsNullOrWhiteSpace(status.Payload.ExpiresUtc)
            ? "Vitalícia"
            : DateTimeOffset.TryParse(status.Payload.ExpiresUtc, out var d) ? d.ToLocalTime().ToString("dd/MM/yyyy") : status.Payload.ExpiresUtc;
        return $"Cliente: {status.Payload.Customer}\r\nLicença: {status.Payload.LicenseId}\r\nMáquina: {status.Payload.MachineId}\r\nValidade: {validity}\r\nRecursos: {string.Join(", ", status.Payload.Features)}";
    }

    private static LicenseStatus ValidateV2(SignedLicense? lic)
    {
        if (lic?.Payload == null || string.IsNullOrWhiteSpace(lic.Signature)) return Invalid("Arquivo de licença inválido.");
        LicensePayload p = lic.Payload;
        if (!string.Equals(p.Product, ProductInfo.ProductCode, StringComparison.Ordinal)) return Invalid("A licença pertence a outro produto.");
        if (!string.Equals(p.MachineId, MachineIdentityService.GetMachineId(), StringComparison.OrdinalIgnoreCase)) return Invalid("A licença está vinculada a outro computador.");
        if (!LicenseCryptography.Verify(p, lic.Signature, LicenseCryptography.CommercialPublicKeyPem)) return Invalid("Assinatura digital da licença inválida.");
        if (!ValidateDates(p.StartsUtc, p.ExpiresUtc, p.Lifetime, out string dateMessage)) return Invalid(dateMessage);
        return new LicenseStatus { Valid = true, Payload = p, Message = "Licença válida." };
    }

    private static LicenseStatus ValidateLegacy(LegacySignedLicense? lic)
    {
        if (lic?.Payload == null || string.IsNullOrWhiteSpace(lic.Signature)) return Invalid("Arquivo de licença inválido.");
        var p = lic.Payload;
        if (!string.Equals(p.Product, ProductInfo.ProductCode, StringComparison.Ordinal)) return Invalid("A licença pertence a outro produto.");
        if (!string.Equals(p.MachineId, MachineIdentityService.GetMachineId(), StringComparison.OrdinalIgnoreCase)) return Invalid("A licença está vinculada a outro computador.");
        if (!LicenseCryptography.VerifyLegacy(p, lic.Signature)) return Invalid("Assinatura digital da licença inválida.");
        if (!ValidateDates("", p.ExpiresUtc, string.IsNullOrWhiteSpace(p.ExpiresUtc), out string dateMessage)) return Invalid(dateMessage);
        return new LicenseStatus
        {
            Valid = true, LegacyLicense = true, Message = "Licença válida (compatibilidade v2.8).",
            Payload = new LicensePayload
            {
                ClientId = p.LicenseId, Customer = p.Customer, MachineId = p.MachineId, Product = p.Product,
                Version = "2.x", LicenseId = p.LicenseId, CreatedUtc = p.IssuedUtc, StartsUtc = p.IssuedUtc,
                ExpiresUtc = p.ExpiresUtc, Lifetime = string.IsNullOrWhiteSpace(p.ExpiresUtc), Features = [p.Features], OfflineHours = 48
            }
        };
    }

    private static bool ValidateDates(string startsUtc, string expiresUtc, bool lifetime, out string message)
    {
        var now = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(startsUtc))
        {
            if (!DateTimeOffset.TryParse(startsUtc, out var start)) { message = "Data inicial da licença inválida."; return false; }
            if (now < start.ToUniversalTime()) { message = $"Licença válida somente a partir de {start.ToLocalTime():dd/MM/yyyy}."; return false; }
        }
        if (!lifetime && !string.IsNullOrWhiteSpace(expiresUtc))
        {
            if (!DateTimeOffset.TryParse(expiresUtc, out var exp)) { message = "Data de validade da licença inválida."; return false; }
            if (now > exp.ToUniversalTime()) { message = $"Licença expirada em {exp.ToLocalTime():dd/MM/yyyy}."; return false; }
        }
        message = "OK"; return true;
    }

    private static LicenseStatus Invalid(string message) => new() { Valid = false, Message = message };
}
