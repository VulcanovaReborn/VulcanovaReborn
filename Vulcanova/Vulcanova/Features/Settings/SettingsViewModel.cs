using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Settings.About;
using Vulcanova.Features.Settings.Donation;
using Vulcanova.Features.Settings.Grades.iOS;
using Vulcanova.Features.Settings.HttpTrafficLogger;
using Vulcanova.Features.Settings.ProfilePhoto;
using Vulcanova.Features.Settings.Theme;
using Vulcanova.Resources;

namespace Vulcanova.Features.Settings;

public class SettingsViewModel : ViewModelBase
{
    private const string DiscordServerUrl = "https://vulcanova.cvp.ovh/discord";

    public string ThemeName => _appSettings.Theme.GetDisplayName();
    public decimal ValueOfPlus => _appSettings.Modifiers.PlusSettings.SelectedValue;
    public decimal ValueOfMinus => _appSettings.Modifiers.MinusSettings.SelectedValue;

    public AccountAwarePageTitleViewModel AccountViewModel { get; }

    private readonly AppSettings _appSettings;
    private readonly IPageDialogService _dialogService;
    private readonly ProfilePhotoStore _profilePhotoStore;

    public ReactiveCommand<Unit, INavigationResult> OpenThemePicker { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenValueOfPlusPicker { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenValueOfMinusPicker { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenHttpTrafficLogger { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenAnalytics { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenAboutPage { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenDonationPage { get; }
    public ReactiveCommand<Unit, Unit> OpenDiscordServer { get; }
    public ReactiveCommand<Unit, Unit> ChangeProfilePhoto { get; }

    public bool DisableReadReceipts
    {
        get => _appSettings.DisableReadReceipts;
        set => _appSettings.DisableReadReceipts = value;
    }

    public bool ForceAverageCalculationByApp
    {
        get => _appSettings.ForceAverageCalculationByApp;
        set => _appSettings.ForceAverageCalculationByApp = value;
    }

    public bool LongPressToShareGrade
    {
        get => _appSettings.LongPressToShareGrade;
        set => _appSettings.LongPressToShareGrade = value;
    }

    public bool HideFailingGrades
    {
        get => _appSettings.HideFailingGrades;
        set => _appSettings.HideFailingGrades = value;
    }

    public bool ShowAttendanceThreshold
    {
        get => _appSettings.ShowAttendanceThreshold;
        set => _appSettings.ShowAttendanceThreshold = value;
    }

    public SettingsViewModel(
        INavigationService navigationService,
        AppSettings appSettings,
        AccountAwarePageTitleViewModel accountViewModel,
        IPageDialogService dialogService,
        ProfilePhotoStore profilePhotoStore) : base(navigationService)
    {
        _appSettings = appSettings;
        _dialogService = dialogService;
        _profilePhotoStore = profilePhotoStore;

        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        _appSettings.WhenAnyValue(x => x.Theme)
            .Skip(1)
            .Subscribe(_ => this.RaisePropertyChanged(nameof(ThemeName)))
            .DisposeWith(Disposables);

        _appSettings.Modifiers.PlusSettings.WhenAnyValue(x => x.SelectedValue)
            .Skip(1)
            .Subscribe(_ => this.RaisePropertyChanged(nameof(ValueOfPlus)))
            .DisposeWith(Disposables);

        _appSettings.Modifiers.MinusSettings.WhenAnyValue(x => x.SelectedValue)
            .Skip(1)
            .Subscribe(_ => this.RaisePropertyChanged(nameof(ValueOfMinus)))
            .DisposeWith(Disposables);

        OpenThemePicker =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(ThemePickerView)));

        OpenValueOfPlusPicker =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(ValueOfPlusPickeriOS)));

        OpenValueOfMinusPicker =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(ValueOfMinusPickeriOS)));

        OpenAnalytics =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(AnalyticsView)));

        OpenHttpTrafficLogger =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(HttpTrafficLoggerView)));

        OpenAboutPage =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(AboutPage)));

        OpenDonationPage =
            ReactiveCommand.CreateFromTask(() => NavigateOrThrowAsync(nameof(DonationPage)));

        ChangeProfilePhoto = ReactiveCommand.CreateFromTask(ChangeProfilePhotoAsync);

        OpenDiscordServer = ReactiveCommand.CreateFromTask(async (Unit _) =>
        {
            await Browser.Default.OpenAsync(DiscordServerUrl, BrowserLaunchMode.External);
        });
    }

    private async Task ChangeProfilePhotoAsync()
    {
        if (AccountViewModel.Account is not { } account)
        {
            return;
        }

        if (AccountViewModel.ProfilePhoto != null)
        {
            var choice = await _dialogService.DisplayActionSheetAsync(Strings.SettingsProfilePhoto,
                Strings.CommonCancel, Strings.ProfilePhotoRemove, Strings.ProfilePhotoChoose);

            if (choice == Strings.ProfilePhotoRemove)
            {
                _profilePhotoStore.Remove(account.Id);
            }

            if (choice != Strings.ProfilePhotoChoose)
            {
                return;
            }
        }

        var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });

        if (photos?.FirstOrDefault() is not { } photo)
        {
            return;
        }

        try
        {
            await using var stream = await photo.OpenReadAsync();
            await _profilePhotoStore.SaveAsync(account.Id, stream);
        }
        catch (Exception)
        {
            await _dialogService.DisplayAlertAsync(Strings.SettingsProfilePhoto, Strings.ProfilePhotoUnreadable, "OK");
        }
    }

    private async Task<INavigationResult> NavigateOrThrowAsync(string route)
    {
        var result = await NavigationService.NavigateAsync(route);
        if (!result.Success)
        {
            throw result.Exception ?? new InvalidOperationException($"Navigation to '{route}' failed.");
        }

        return result;
    }
}
