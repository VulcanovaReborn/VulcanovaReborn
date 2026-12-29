using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Vulcanova.Core.Layout;

namespace Vulcanova.Features.Settings.About;

public partial class AboutPage : ContentPage
{
    private const string GlowAnimationName = "Glow";
    private const uint GlowDuration = 6000;

    public AboutPage()
    {
        InitializeComponent();
        VersionLabel.Text = $"v{AppInfo.VersionString}";
        Glow.SetAppTheme<Brush>(Shape.FillProperty, CreateGlowBrush("LightErrorColor"), CreateGlowBrush("DarkPrimaryColor"));
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        new Animation
        {
            { 0, 0.5, new Animation(ShowGlow, 0, 1, Easing.SinInOut) },
            { 0.5, 1, new Animation(ShowGlow, 1, 0, Easing.SinInOut) }
        }.Commit(this, GlowAnimationName, length: GlowDuration, repeat: () => true);
    }

    protected override void OnDisappearing()
    {
        this.AbortAnimation(GlowAnimationName);
        base.OnDisappearing();
    }

    private void ShowGlow(double intensity)
    {
        Glow.Opacity = 0.55 + 0.25 * intensity;
        Glow.Scale = 0.92 + 0.08 * intensity;
    }

    private static RadialGradientBrush CreateGlowBrush(string colorKey)
    {
        var color = ThemeUtility.GetColor(colorKey);

        return new RadialGradientBrush(
        [
            new GradientStop(color.WithAlpha(0.3f), 0.35f),
            new GradientStop(color.WithAlpha(0.1f), 0.7f),
            new GradientStop(color.WithAlpha(0), 1)
        ]);
    }
}
