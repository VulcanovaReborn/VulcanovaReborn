using Prism.Ioc;
using Prism.Navigation;

namespace Vulcanova.Core.Layout;

public static class Config
{
    public static void RegisterLayout(this IContainerRegistry container)
    {
        container.RegisterScoped<INavigationService, SheetPageNavigationService>();

        container.RegisterForNavigation<MainNavigationPage, ErrorHandlingNavigationPageViewModel>();
        container.RegisterForNavigation<HomeTabbedPage>();
    }
}
