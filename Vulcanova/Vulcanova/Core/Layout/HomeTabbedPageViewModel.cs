using System;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Auth;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Core.Layout;

public partial class HomeTabbedPageViewModel : ViewModelBase
{
    public ReactiveCommand<string, string> UpdateTitle { get; }
    public ReactiveCommand<Unit, Unit> SyncAccounts { get; }

    private readonly ObservableAsPropertyHelper<string> _title;
    public string Title => _title?.Value;

    public HomeTabbedPageViewModel(INavigationService navigationService, AccountSyncService accountSyncService) : base(navigationService)
    {
        UpdateTitle = ReactiveCommand.Create<string, string>(t => t);

        _title = UpdateTitle.ToProperty(this, vm => vm.Title);

        SyncAccounts = ReactiveCommand.CreateFromTask<Unit, Unit>(async _ =>
        {
            await accountSyncService.SyncAccountsIfRequiredAsync();

            return default;
        });

        SyncAccounts.Execute().SubscribeAndIgnoreErrors();
    }
}