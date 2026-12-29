using Foundation;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;
using UIKit;
using Vulcanova.Platforms.iOS;

namespace Vulcanova;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        UINavigationBar.Appearance.TintColor = UiHelper.PrimaryColor;

        return base.FinishedLaunching(application, launchOptions);
    }
}
