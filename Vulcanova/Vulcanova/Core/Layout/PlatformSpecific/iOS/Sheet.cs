using Microsoft.Maui.Controls;

namespace Vulcanova.Core.Layout.PlatformSpecific.iOS;

public static class Sheet
{
    public static readonly BindableProperty MediumDetentProperty =
        BindableProperty.CreateAttached("MediumDetent", typeof(bool), typeof(Sheet), true);

    public static bool GetMediumDetent(BindableObject element) => (bool)element.GetValue(MediumDetentProperty);

    public static void SetMediumDetent(BindableObject element, bool value) =>
        element.SetValue(MediumDetentProperty, value);

    public static readonly BindableProperty LargeDetentProperty =
        BindableProperty.CreateAttached("LargeDetent", typeof(bool), typeof(Sheet), true);

    public static bool GetLargeDetent(BindableObject element) => (bool)element.GetValue(LargeDetentProperty);

    public static void SetLargeDetent(BindableObject element, bool value) =>
        element.SetValue(LargeDetentProperty, value);

    public static readonly BindableProperty HeightProperty =
        BindableProperty.CreateAttached("Height", typeof(double), typeof(Sheet), 0d);

    public static double GetHeight(BindableObject element) => (double)element.GetValue(HeightProperty);

    public static void SetHeight(BindableObject element, double value) =>
        element.SetValue(HeightProperty, value);

    public static readonly BindableProperty PrefersGrabberVisibleProperty =
        BindableProperty.CreateAttached("PrefersGrabberVisible", typeof(bool), typeof(Sheet), true);

    public static bool GetPrefersGrabberVisible(BindableObject element) =>
        (bool)element.GetValue(PrefersGrabberVisibleProperty);

    public static void SetPrefersGrabberVisible(BindableObject element, bool value) =>
        element.SetValue(PrefersGrabberVisibleProperty, value);

    public static readonly BindableProperty PrefersScrollingExpandsWhenScrolledToEdgeProperty =
        BindableProperty.CreateAttached("PrefersScrollingExpandsWhenScrolledToEdge", typeof(bool), typeof(Sheet), true);

    public static bool GetPrefersScrollingExpandsWhenScrolledToEdge(BindableObject element) =>
        (bool)element.GetValue(PrefersScrollingExpandsWhenScrolledToEdgeProperty);

    public static void SetPrefersScrollingExpandsWhenScrolledToEdge(BindableObject element, bool value) =>
        element.SetValue(PrefersScrollingExpandsWhenScrolledToEdgeProperty, value);

    public static readonly BindableProperty HasCloseButtonProperty =
        BindableProperty.CreateAttached("HasCloseButton", typeof(bool), typeof(Sheet), true);

    public static bool GetHasCloseButton(BindableObject element) => (bool)element.GetValue(HasCloseButtonProperty);

    public static void SetHasCloseButton(BindableObject element, bool value) =>
        element.SetValue(HasCloseButtonProperty, value);
}
