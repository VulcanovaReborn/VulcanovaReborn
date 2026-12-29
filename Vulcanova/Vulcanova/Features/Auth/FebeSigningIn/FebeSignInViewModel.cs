using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Mvvm;

namespace Vulcanova.Features.Auth.FebeSigningIn;

public partial class FebeSignInViewModel : ViewModelBase
{
    private const string DefaultPath = "/febe";

    public ReactiveCommand<Unit, Unit> SignIn { get; }

    [Reactive] public partial string Address { get; set; }

    private readonly IAuthenticationService _authenticationService;
    private readonly AccountsManager _accountsManager;

    public FebeSignInViewModel(
        INavigationService navigationService,
        IAuthenticationService authenticationService,
        AccountsManager accountsManager) : base(navigationService)
    {
        _authenticationService = authenticationService;
        _accountsManager = accountsManager;

        SignIn = ReactiveCommand.CreateFromTask(SignInAsync,
            this.WhenAnyValue(vm => vm.Address, address => !string.IsNullOrWhiteSpace(address)));
    }

    private async Task SignInAsync()
    {
        var accounts = await _authenticationService.AuthenticateWithFebeAsync(GetInstanceUrl(Address));

        await _accountsManager.AddAccountsAsync(accounts);
        await _accountsManager.OpenAccountAndMarkAsCurrentAsync(accounts.First().Id);
    }

    private static string GetInstanceUrl(string address)
    {
        var url = address.Trim();

        if (!url.Contains("://"))
        {
            url = $"https://{url}";
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new JournalException(JournalErrorCode.InvalidAddress);
        }

        var path = uri.AbsolutePath.TrimEnd('/');

        return uri.GetLeftPart(UriPartial.Authority) + (path.Length == 0 ? DefaultPath : path);
    }
}
