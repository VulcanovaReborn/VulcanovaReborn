using Prism.Ioc;

namespace Vulcanova.Features.CustomEntries;

public static class Config
{
    public static void RegisterCustomEntries(this IContainerRegistry container)
    {
        container.RegisterForNavigation<CustomEntryView, CustomEntryViewModel>();
    }
}
