using Prism.Ioc;

namespace Vulcanova.Features.Analytics;

public static class Config
{
    public static void RegisterAnalytics(this IContainerRegistry container)
    {
        container.RegisterForNavigation<AnalyticsView, AnalyticsViewModel>();

        container.RegisterSingleton<AccountBackends>();
        container.RegisterSingleton<InstallReporter>();
        container.RegisterSingleton<ErrorReporter>();
    }
}
