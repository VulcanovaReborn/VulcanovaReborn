using System;
using System.Reactive;
using Mopups.Services;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Shared;

namespace Vulcanova.Core.Layout;

public class ErrorHandlingNavigationPageViewModel : ViewModelBase
{
    public ErrorHandlingNavigationPageViewModel(
        INavigationService navigationService,
        IPageDialogService dialogService,
        AccountsManager accountsManager) : base(navigationService)
    {
        ShowErrorDetails = ReactiveCommand.CreateFromTask(async (Exception ex) =>
        {
            await MopupService.Instance.PushAsync(new ErrorDetailsPopup(ex.ToString()));
            return Unit.Default;
        });

        ShowSignInAlert = ReactiveCommand.CreateFromTask(async (Exception ex) =>
        {
            await accountsManager.RemoveExpiredAccountsAsync(ex);
            return Unit.Default;
        });
    }

    public ReactiveCommand<Exception, Unit> ShowErrorDetails { get; }
    public ReactiveCommand<Exception, Unit> ShowSignInAlert { get; }
}
