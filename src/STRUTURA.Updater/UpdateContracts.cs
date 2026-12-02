namespace STRUTURA.Updater;

public sealed record UpdateManifest(
    string Product,
    string CurrentChannel,
    string Version,
    bool Mandatory,
    string PackageUrl,
    string Sha256,
    string Signature,
    string MinimumLicenseVersion);

public interface IUpdateService
{
    Task<UpdateManifest?> CheckAsync(string installedVersion, CancellationToken cancellationToken = default);
    Task<string> DownloadAsync(UpdateManifest manifest, IProgress<int>? progress = null, CancellationToken cancellationToken = default);
}
