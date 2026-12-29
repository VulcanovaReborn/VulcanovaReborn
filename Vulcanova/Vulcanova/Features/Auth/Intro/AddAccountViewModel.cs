using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth.FebeSigningIn;
using Vulcanova.Features.Auth.ProviderSigningIn;
using Vulcanova.Resources;

namespace Vulcanova.Features.Auth.Intro;

public sealed partial class AddAccountViewModel : ViewModelBase
{
    private static readonly JournalProvider Febe = new("febe", "FEBE", Strings.FebeDescription, null,
        "resource://Vulcanova.Resources.Icons.flask-outline.svg", []);

    private const int TapsRevealingFebe = 7;

    [Reactive] public partial IReadOnlyList<JournalProvider> Providers { get; private set; }

    public ReactiveCommand<Unit, Unit> TapHeading { get; }

    public ReactiveCommand<JournalProvider, INavigationResult> OpenProvider { get; }

    private int _headingTaps;

    public AddAccountViewModel(INavigationService navigationService, JournalClientProvider journal)
        : base(navigationService)
    {
        Providers = journal.IsAvailable ? journal.Client.Providers : [Febe];

        TapHeading = ReactiveCommand.Create(CountHeadingTap);

        OpenProvider = ReactiveCommand.CreateFromTask<JournalProvider, INavigationResult>(OpenProviderAsync);
    }

    private void CountHeadingTap()
    {
        _headingTaps++;

        if (_headingTaps == TapsRevealingFebe && !Providers.Contains(Febe))
        {
            Providers = [.. Providers, Febe];
        }
    }

    private Task<INavigationResult> OpenProviderAsync(JournalProvider provider) => provider == Febe
        ? NavigationService.NavigateAsync(nameof(FebeSignInView))
        : NavigationService.NavigateAsync(nameof(ProviderSignInView),
            (nameof(ProviderSignInViewModel.Provider), provider));
}
