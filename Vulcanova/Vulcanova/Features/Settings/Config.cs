using Prism.Ioc;
using Vulcanova.Features.Settings.About;
using Vulcanova.Features.Settings.Donation;
using Vulcanova.Features.Settings.Grades;
using Vulcanova.Features.Settings.Grades.Android;
using Vulcanova.Features.Settings.Grades.iOS;
using Vulcanova.Features.Settings.HttpTrafficLogger;
using Vulcanova.Features.Settings.ProfilePhoto;
using Vulcanova.Features.Settings.Theme;

namespace Vulcanova.Features.Settings;

public static class Config
{
    public static void RegisterSettings(this IContainerRegistry container)
    {
        container.RegisterSingleton<AppSettings>();

#if IOS
        container.RegisterForNavigation<ValueOfPlusPickeriOS, ValueOfPlusPickerViewModel>(nameof(ValueOfPlusPickeriOS));
        container.RegisterForNavigation<ValueOfMinusPickeriOS, ValueOfMinusPickerViewModel>(nameof(ValueOfMinusPickeriOS));
#elif ANDROID
        container.RegisterForNavigation<ValueOfPlusPickerAndroid, ValueOfPlusPickerViewModel>(nameof(ValueOfPlusPickeriOS));
        container.RegisterForNavigation<ValueOfMinusPickerAndroid, ValueOfMinusPickerViewModel>(nameof(ValueOfMinusPickeriOS));
#endif

        container.RegisterForNavigation<ThemePickerView, ThemePickerViewModel>();

        container.RegisterHttpTrafficLogger();

        container.RegisterForNavigation<AboutPage>();
        container.RegisterForNavigation<DonationPage>();

        container.RegisterSingleton<ProfilePhotoStore>();
    }
}
