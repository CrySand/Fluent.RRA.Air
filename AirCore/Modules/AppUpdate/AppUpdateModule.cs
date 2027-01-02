using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.AppUpdate;

/// <summary>
/// Compares the running launcher version with the newest release published in
/// the Git repository. This module is read-only: it never downloads or installs
/// anything and only reports the result so the UI can link to the repository.
/// </summary>
public sealed class AppUpdateModule
{
    public const string RepositoryUrl = "https://github.com/CrySand/Fluent.RRA.Air";
    public const string ReleasesLatestUrl = RepositoryUrl + "/releases/latest";

    private readonly IAppUpdateProvider provider;

    public AppUpdateModule(IAppUpdateProvider provider)
    {
        this.provider = provider;
    }

    public async Task<AppUpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        string current = AirVersion.Current;
        try
        {
            AppUpdateRelease release = await provider.GetLatestReleaseAsync(cancellationToken).ConfigureAwait(false);
            string latest = NormalizeTag(release.TagName);
            if (ParseVersion(latest) is null)
                throw new InvalidDataException("Git 上的最新版本号无法识别：" + release.TagName);
            string url = IsRepositoryUrl(release.ReleaseUrl) ? release.ReleaseUrl : ReleasesLatestUrl;
            return new AppUpdateCheckResult(true, current, latest, IsNewerVersion(latest, current), url, RepositoryUrl);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new AppUpdateCheckResult(false, current, null, false, ReleasesLatestUrl, RepositoryUrl, ex.Message);
        }
    }

    public static string NormalizeTag(string? tag) => (tag ?? string.Empty).Trim().TrimStart('v', 'V').Trim();

    public static bool IsNewerVersion(string? latest, string? current)
    {
        int[]? latestParts = ParseVersion(latest);
        int[]? currentParts = ParseVersion(current);
        return latestParts is not null && currentParts is not null && Compare(latestParts, currentParts) > 0;
    }

    public static int[]? ParseVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return null;
        string text = version.Trim().TrimStart('v', 'V');
        string[] parts = text.Split('.');
        if (parts.Length is < 2 or > 4) return null;
        var result = new int[4];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int value)) return null;
            result[i] = value;
        }
        return result;
    }

    private static int Compare(int[] left, int[] right)
    {
        for (int i = 0; i < 4; i++)
        {
            int diff = left[i].CompareTo(right[i]);
            if (diff != 0) return diff;
        }
        return 0;
    }

    private static bool IsRepositoryUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.StartsWith("/CrySand/Fluent.RRA.Air", StringComparison.OrdinalIgnoreCase);
}
