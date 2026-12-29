using System;
using System.Diagnostics;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using ReactiveUI;
using Vulcanova.Features.Notices;
using Vulcanova.Features.Settings;

namespace Vulcanova.Features.Analytics;

public sealed class InstallReporter
{
    private const string IdKey = "Lantern_InstallId";
    private const string ReportedAtKey = "Lantern_ReportedAt";
    private const string ReportedVersionKey = "Lantern_ReportedVersion";
    private const string ReportedBackendsKey = "Lantern_ReportedBackends";

    private static readonly TimeSpan Interval = TimeSpan.FromHours(20);

    private readonly LanternClient _client;
    private readonly AppSettings _settings;
    private readonly Lazy<AccountBackends> _accountBackends;
    private readonly Lock _idLock = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public InstallReporter(LanternClient client, AppSettings settings, Lazy<AccountBackends> accountBackends)
    {
        _client = client;
        _settings = settings;
        _accountBackends = accountBackends;

        GetOrCreateId();

        settings.WhenAnyValue(x => x.ReportInstalls)
            .Skip(1)
            .Subscribe(_ => ReportAsync());
    }

    public async Task ReportAsync()
    {
        if (!_client.IsConfigured || !_settings.IsAnalyticsIntroduced || !await _semaphore.WaitAsync(0))
        {
            return;
        }

        try
        {
            if (GetInstallId() is not { } id)
            {
                return;
            }

            var backends = await GetBackendsAsync();
            var backendsText = backends == null ? null : string.Join(',', backends);
            var sinceLastReport = DateTime.UtcNow - Preferences.Get(ReportedAtKey, DateTime.MinValue);

            if (sinceLastReport >= TimeSpan.Zero && sinceLastReport < Interval
                && Preferences.Get(ReportedVersionKey, null) == AppInfo.VersionString
                && (backendsText == null || Preferences.Get(ReportedBackendsKey, null) == backendsText))
            {
                return;
            }

            await _client.ReportInstallAsync(new InstallReport(
                id,
                DeviceInfo.Platform.ToString().ToLowerInvariant(),
                DeviceInfo.Version.Major.ToString(),
                AppInfo.VersionString,
                backends));

            Preferences.Set(ReportedAtKey, DateTime.UtcNow);
            Preferences.Set(ReportedVersionKey, AppInfo.VersionString);

            if (backendsText != null)
            {
                Preferences.Set(ReportedBackendsKey, backendsText);
            }
        }
        catch (Exception e) when (LanternClient.IsUnavailable(e))
        {
            // The next attempt comes with the next app start.
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<string[]> GetBackendsAsync()
    {
        try
        {
            return await _accountBackends.Value.GetAsync();
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Failed to read the used backends: {e}");
            return null;
        }
    }

    public Guid? GetInstallId() => _settings.ReportInstalls ? GetOrCreateId() : null;

    public Guid GetOrCreateId()
    {
        lock (_idLock)
        {
            if (Guid.TryParse(Preferences.Get(IdKey, null), out var id))
            {
                return id;
            }

            id = Guid.NewGuid();
            Preferences.Set(IdKey, id.ToString());

            return id;
        }
    }
}
