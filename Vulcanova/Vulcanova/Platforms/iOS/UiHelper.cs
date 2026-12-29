using System.Linq;
using Microsoft.Maui.Platform;
using UIKit;
using Vulcanova.Core.Layout;

namespace Vulcanova.Platforms.iOS;

public static class UiHelper
{
    public static UIColor PrimaryColor { get; } = new(traits =>
        ThemeUtility.GetColor(traits.UserInterfaceStyle == UIUserInterfaceStyle.Dark
            ? "DarkPrimaryColor"
            : "LightPrimaryColor").ToPlatform());

    public static UIViewController GetTopViewController()
    {
        var window = UIApplication.SharedApplication.GetKeyWindow();
        var vc = window?.RootViewController;
        while (vc is { PresentedViewController: { } })
        {
            vc = vc.PresentedViewController;
        }

        if (vc is UINavigationController { ViewControllers: { Length: > 0 } } navController)
        {
            vc = navController.ViewControllers.Last();
        }

        return vc;
    }

    public static UIWindow GetKeyWindow(this UIApplication application)
    {
        return application
            .ConnectedScenes
            .ToArray()
            .OfType<UIWindowScene>()
            .SelectMany(scene => scene.Windows)
            .FirstOrDefault(window => window.IsKeyWindow);
    }
}
