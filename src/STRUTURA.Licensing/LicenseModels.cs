using System.Text.Json.Serialization;

namespace STRUTURA.Licensing;

public sealed class LicensePayload
{
    [JsonPropertyName("ClientId")] public string ClientId { get; set; } = "";
    [JsonPropertyName("Customer")] public string Customer { get; set; } = "";
    [JsonPropertyName("MachineId")] public string MachineId { get; set; } = "";
    [JsonPropertyName("Product")] public string Product { get; set; } = "";
    [JsonPropertyName("Version")] public string Version { get; set; } = "";
    [JsonPropertyName("LicenseId")] public string LicenseId { get; set; } = "";
    [JsonPropertyName("CreatedUtc")] public string CreatedUtc { get; set; } = "";
    [JsonPropertyName("StartsUtc")] public string StartsUtc { get; set; } = "";
    [JsonPropertyName("ExpiresUtc")] public string ExpiresUtc { get; set; } = "";
    [JsonPropertyName("Lifetime")] public bool Lifetime { get; set; }
    [JsonPropertyName("Features")] public string[] Features { get; set; } = ["FULL"];
    [JsonPropertyName("OfflineHours")] public int OfflineHours { get; set; } = 48;
}

public sealed class SignedLicense
{
    [JsonPropertyName("SchemaVersion")] public int SchemaVersion { get; set; } = 2;
    [JsonPropertyName("KeyId")] public string KeyId { get; set; } = "2026-commercial-01";
    [JsonPropertyName("Payload")] public LicensePayload Payload { get; set; } = new();
    [JsonPropertyName("Signature")] public string Signature { get; set; } = "";
}

public sealed class LicenseStatus
{
    public bool Valid { get; set; }
    public string Message { get; set; } = "";
    public LicensePayload? Payload { get; set; }
    public bool LegacyLicense { get; set; }
}

internal sealed class LegacyLicensePayload
{
    public string Product { get; set; } = "";
    public string LicenseId { get; set; } = "";
    public string Customer { get; set; } = "";
    public string MachineId { get; set; } = "";
    public string IssuedUtc { get; set; } = "";
    public string ExpiresUtc { get; set; } = "";
    public string Features { get; set; } = "FULL";
}

internal sealed class LegacySignedLicense
{
    public LegacyLicensePayload Payload { get; set; } = new();
    public string Signature { get; set; } = "";
}
