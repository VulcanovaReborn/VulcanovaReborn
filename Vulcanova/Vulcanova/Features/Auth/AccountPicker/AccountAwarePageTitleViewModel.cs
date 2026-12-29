using Vulcanova.Core.Rx;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Layout;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Auth.Intro;
using Vulcanova.Features.Settings.ProfilePhoto;
using Vulcanova.Features.Shared;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Features.Auth.AccountPicker;

public partial class AccountAwarePageTitleViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _disposables = new();

    private readonly ObservableAsPropertyHelper<Account> _account;
    public Account Account => _account?.Value;

    [Reactive] public partial string ProfilePhoto { get; private set; }

    public ReactiveCommand<Unit, Unit> ShowAccountsDialog { get; }
    
    public ReactiveCommand<int, Account> LoadAccount { get; }
    
    public ReactiveCommand<Unit, Unit> OpenAddAccountPage { get; }
    
    public ReactiveCommand<int, Unit> OpenAccount { get; }

    public AccountAwarePageTitleViewModel(
        AccountContext accountContext,
        IAccountRepository accountRepository,
        AccountsManager accountsManager,
        INavigationService navigationService,
        ProfilePhotoStore profilePhotoStore)
    {
        LoadAccount = ReactiveCommand.CreateFromTask(async (int accountId) 
            => await accountRepository.GetByIdAsync(accountId));

        _account = LoadAccount.ToProperty(this, vm => vm.Account);

        this.WhenAnyValue(vm => vm.Account)
            .WhereNotNull()
            .Select(account => account.Id)
            .Merge(MessageBus.Current.Listen<ProfilePhotoChangedEvent>()
                .Select(change => change.AccountId)
                .Where(accountId => accountId == Account?.Id))
            .Subscribe(accountId => ProfilePhoto = profilePhotoStore.GetPath(accountId))
            .DisposeWith(_disposables);

        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(acc => acc.Id)
            .InvokeCommandWhenReady(LoadAccount)
            .DisposeWith(_disposables);

        ShowAccountsDialog = ReactiveCommand.CreateFromTask<Unit>(async _
            =>
        {
            await navigationService.NavigateAsync(nameof(AccountPickerView));
        });

        OpenAddAccountPage = ReactiveCommand.CreateFromTask<Unit>(
            async _ =>
            {
                await navigationService.NavigateAsync(
                    $"{nameof(OnboardingNavigationPage)}/{nameof(IntroView)}",
                    new NavigationParameters { { KnownNavigationParameters.UseModalNavigation, true } });
            });
        
        OpenAccount = ReactiveCommand.CreateFromTask<int>(
            async accountId =>
            {
                await accountsManager.OpenAccountAndMarkAsCurrentAsync(accountId, false);
            });
    }

    public void Dispose() => _disposables.Dispose();
}