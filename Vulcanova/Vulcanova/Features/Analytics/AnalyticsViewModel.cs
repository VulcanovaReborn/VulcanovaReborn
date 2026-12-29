using ReactiveUI;
using Vulcanova.Features.Settings;

namespace Vulcanova.Features.Analytics;

public sealed class AnalyticsViewModel : ReactiveObject
{
    public AppSettings Settings { get; }

    public string InstallId { get; }

    public AnalyticsViewModel(AppSettings settings, InstallReporter installReporter)
    {
        Settings = settings;
        InstallId = installReporter.GetOrCreateId().ToString();
    }
}
