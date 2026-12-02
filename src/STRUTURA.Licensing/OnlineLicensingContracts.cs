namespace STRUTURA.Licensing;

// Contratos preparados para a futura STRUTURA.API/Server sem alterar o plugin.
public sealed record OnlineValidationRequest(string Product, string Version, string MachineId, string LicenseId);
public sealed record OnlineValidationResponse(bool Valid, bool Blocked, string? ExpiresUtc, int OfflineHours, string? OfflineToken, string? Message);

public interface ILicenseServerClient
{
    Task<OnlineValidationResponse> ValidateAsync(OnlineValidationRequest request, CancellationToken cancellationToken = default);
}

public interface IOfflineTokenStore
{
    Task SaveAsync(string token, DateTimeOffset validatedAtUtc, CancellationToken cancellationToken = default);
    Task<(string? Token, DateTimeOffset? ValidatedAtUtc)> LoadAsync(CancellationToken cancellationToken = default);
}
