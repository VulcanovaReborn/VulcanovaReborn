using Microsoft.Maui.ApplicationModel;
using Prism.Navigation;
using Vulcanova.Core.Mvvm;

namespace Vulcanova.Features.Settings.Theme;

public class ThemePickerViewModel : ViewModelBase
{
    private readonly AppSettings _appSettings;

    public AppTheme SelectedTheme
    {
        get => _appSettings.Theme;
        set => _appSettings.Theme = value;
    }

    public ThemePickerViewModel(INavigationService navigationService, AppSettings appSettings) : base(navigationService)
    {
        _appSettings = appSettings;
    }
}
