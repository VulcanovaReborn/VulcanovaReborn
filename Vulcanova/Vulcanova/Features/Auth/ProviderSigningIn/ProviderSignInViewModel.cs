using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth.ScanningQrCode;

namespace Vulcanova.Features.Auth.ProviderSigningIn;

public partial class ProviderSignInViewModel : ViewModelBase, IInitialize
{
    public ReactiveCommand<Unit, Unit> SignIn { get; }
    public ReactiveCommand<Unit, INavigationResult> ScanQrCode { get; }
    public ReactiveCommand<JournalAddress, Unit> SelectAddress { get; }

    [Reactive] public partial JournalProvider Provider { get; private set; }
    [Reactive] public partial IReadOnlyList<ProviderFieldViewModel> Fields { get; private set; }

    private readonly IAuthenticationService _authenticationService;
    private readonly AccountsManager _accountsManager;

    public ProviderSignInViewModel(
        INavigationService navigationService,
        IAuthenticationService authenticationService,
        AccountsManager accountsManager) : base(navigationService)
    {
        _authenticationService = authenticationService;
        _accountsManager = accountsManager;

        var isComplete = this.WhenAnyValue(vm => vm.Fields)
            .WhereNotNull()
            .Select(fields => fields
                .Select(x => x.WhenAnyValue(x => x.Text, text => !string.IsNullOrWhiteSpace(text)))
                .CombineLatest(filled => filled.All(x => x)))
            .Switch()
            .StartWith(false);

        SignIn = ReactiveCommand.CreateFromTask(SignInAsync, isComplete);

        ScanQrCode = ReactiveCommand.CreateFromTask(() =>
            NavigationService.NavigateAsync(nameof(QrScannerView)));

        SelectAddress = ReactiveCommand.Create((JournalAddress address) =>
        {
            Fields.First(x => x.Kind == JournalFieldKind.Url).Text = address.Url;
        });
    }

    public void Initialize(INavigationParameters parameters)
    {
        Provider = (JournalProvider) parameters[nameof(Provider)];
        Fields = Provider.Fields.Select(x => new ProviderFieldViewModel(x)).ToArray();
    }

    private async Task SignInAsync()
    {
        var fields = Fields.ToDictionary(x => x.Key, x => x.Value);

        try
        {
            var accounts = await _authenticationService.AuthenticateWithProviderAsync(Provider, fields);

            await _accountsManager.AddAccountsAsync(accounts);
            await _accountsManager.OpenAccountAndMarkAsCurrentAsync(accounts.First().Id);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
