using System;
using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Microsoft.Maui;
using Vulcanova.Platforms.Android;

namespace Vulcanova;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    Icon = "@mipmap/ic_launcher",
    RoundIcon = "@mipmap/ic_launcher_round",
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle savedInstanceState)
    {
        SheetPopper.Context = this;
        base.OnCreate(savedInstanceState);

        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            Window?.SetStatusBarColor(Color.Argb(255, 0, 0, 0));
        }
    }
}
