using System.Reactive;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Settings;
using Microsoft.Maui.ApplicationModel;

namespace Vulcanova.Features.Auth.Intro;

public class IntroViewModel : ViewModelBase
{
    public ReactiveCommand<Unit, INavigationResult> AddAccount { get; }
    public ReactiveCommand<Unit, INavigationResult> OpenAnalytics { get; }
    public ReactiveCommand<Unit, bool> OpenProjectWebsite { get; }

    public IntroViewModel(
        INavigationService navigationService,
        AppSettings settings,
        InstallReporter installReporter,
        ErrorReporter errorReporter) : base(navigationService)
    {
        AddAccount = ReactiveCommand.CreateFromTask(() =>
        {
            settings.IsAnalyticsIntroduced = true;
            _ = installReporter.ReportAsync();
            _ = errorReporter.SendWaitingAsync();

            return NavigationService.NavigateAsync(nameof(AddAccountView));
        });

        OpenAnalytics = ReactiveCommand.CreateFromTask(() =>
            NavigationService.NavigateAsync(nameof(AnalyticsView)));

        OpenProjectWebsite = ReactiveCommand.CreateFromTask(() =>
            Browser.OpenAsync("https://vulcanova.cvp.ovh",
                BrowserLaunchMode.SystemPreferred));
    }
}