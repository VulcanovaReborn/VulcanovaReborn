using Microsoft.Maui.Controls;

namespace Vulcanova.Core.Layout;

public static class BorderlessEntry
{
    public static readonly BindableProperty IsBorderlessProperty = BindableProperty.CreateAttached(
        "IsBorderless",
        typeof(bool),
        typeof(BorderlessEntry),
        false);

    public static bool GetIsBorderless(BindableObject view) => (bool)view.GetValue(IsBorderlessProperty);

    public static void SetIsBorderless(BindableObject view, bool value) => view.SetValue(IsBorderlessProperty, value);
}
