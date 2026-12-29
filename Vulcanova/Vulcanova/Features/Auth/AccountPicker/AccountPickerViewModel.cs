using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Auth.Intro;
using Vulcanova.Features.Settings.ProfilePhoto;
using Vulcanova.Resources;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Features.Auth.AccountPicker;

public partial class AccountPickerViewModel : ViewModelBase, IInitializeAsync
{
    public ReactiveCommand<int, Unit> OpenAccount { get; }
    public ReactiveCommand<Unit, Unit> OpenAddAccountPage { get; }
    public ReactiveCommand<int, Unit> DeleteAccount { get; }

    [Reactive]
    public partial IReadOnlyCollection<Account> AvailableAccounts { get; private set; }

    private readonly IAccountRepository _accountRepository;
    private readonly AccountsManager _accountsManager;
    private readonly JournalClientProvider _journal;
    private readonly ProfilePhotoStore _profilePhotoStore;
    private readonly IPageDialogService _dialogService;

    public AccountPickerViewModel(
        INavigationService navigationService,
        IAccountRepository accountRepository,
        AccountsManager accountsManager,
        JournalClientProvider journal,
        ProfilePhotoStore profilePhotoStore,
        IPageDialogService dialogService) : base(navigationService)
    {
        _journal = journal;
        _profilePhotoStore = profilePhotoStore;
        _dialogService = dialogService;
        _accountRepository = accountRepository;
        _accountsManager = accountsManager;
        OpenAddAccountPage = ReactiveCommand.CreateFromTask<Unit>(
            async _ =>
            {
                var result = await navigationService.NavigateAsync(
                    $"{nameof(OnboardingNavigationPage)}/{nameof(IntroView)}",
                    new NavigationParameters { { KnownNavigationParameters.UseModalNavigation, true } });

                if (!result.Success)
                {
                    throw result.Exception ?? new InvalidOperationException("Failed to open add account page.");
                }
            });
        
        OpenAccount = ReactiveCommand.CreateFromTask<int>(
            async accountId =>
            {
                await accountsManager.OpenAccountAndMarkAsCurrentAsync(accountId, false);

                await navigationService.GoBackAsync();
            });

        DeleteAccount = ReactiveCommand.CreateFromTask<int>(DeleteAccountAsync);
    }

    private async Task DeleteAccountAsync(int accountId)
    {
        var account = AvailableAccounts.Single(x => x.Id == accountId);
        var owner = $"{account.Pupil.FirstName} {account.Pupil.Surname}, {account.SchoolAndClass}";

        if (!await _dialogService.DisplayAlertAsync(Strings.SignOutConfirmationTitle,
                string.Format(Strings.SignOutConfirmationMessage, owner), Strings.AccountPickerSignOut, Strings.CommonCancel))
        {
            return;
        }

        await _accountsManager.DeleteAccountAsync(accountId);

        await LoadAccountsAsync();
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public Task InitializeAsync(INavigationParameters parameters) => LoadAccountsAsync();

    private async Task LoadAccountsAsync()
    {
        var accounts = await _accountRepository.GetAccountsAsync();

        foreach (var account in accounts)
        {
            account.ProfilePhoto = _profilePhotoStore.GetPath(account.Id);
            await SetRegisterAsync(account);
        }

        AvailableAccounts = accounts;
    }

    private async Task SetRegisterAsync(Account account)
    {
        if (!account.UsesJournalClient)
        {
            account.RegisterName = "FEBE";
            account.RegisterIcon = "resource://Vulcanova.Resources.Icons.flask-outline.svg";
        }
        else if (_journal.IsAvailable && await _journal.Client.GetProviderAsync(account) is { } provider)
        {
            account.RegisterName = provider.Name;
            account.RegisterIcon = provider.Icon;
        }
    }
}