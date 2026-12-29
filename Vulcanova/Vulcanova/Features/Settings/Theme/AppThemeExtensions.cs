using Microsoft.Maui.ApplicationModel;
using Vulcanova.Resources;

namespace Vulcanova.Features.Settings.Theme;

public static class AppThemeExtensions
{
    public static string GetDisplayName(this AppTheme theme) => theme switch
    {
        AppTheme.Light => Strings.SettingsThemeLight,
        AppTheme.Dark => Strings.SettingsThemeDark,
        _ => Strings.SettingsThemeSystem
    };
}
