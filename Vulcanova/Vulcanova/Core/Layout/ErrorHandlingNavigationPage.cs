using System;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using System.Windows.Input;
using Mopups.Services;
using ReactiveUI;
using ReactiveUI.Maui;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Core.Rx;
using Vulcanova.Resources;

namespace Vulcanova.Core.Layout;

public abstract class ErrorHandlingNavigationPage<TViewModel> : ReactiveNavigationPage<TViewModel>
    where TViewModel : ErrorHandlingNavigationPageViewModel
{
    private IDisposable _errorHandler;

    protected override void OnParentSet()
    {
        base.OnParentSet();

        _errorHandler?.Dispose();
        _errorHandler = Parent == null ? null : Interactions.Errors.RegisterHandler(HandleErrorAsync);
    }

    private async Task HandleErrorAsync(IInteractionContext<ExceptionDescriptor, Unit> ctx)
    {
        var (title, message, icon, action, command, parameter) = ctx.Input.Kind switch
        {
            ExceptionKind.SessionError => (
                Strings.SessionErrorPopupTitle,
                Strings.SessionErrorAlertMessage,
                "resource://Vulcanova.Resources.Icons.alert-circle-outline.svg",
                Strings.SessionErrorAlertAction,
                (ICommand)ViewModel.ShowSignInAlert,
                (object)ctx.Input.Exception),

            _ => (
                Strings.ErrorAlertTitle,
                ctx.Input.Exception.Message,
                "resource://Vulcanova.Resources.Icons.close-circle.svg",
                Strings.ShowErrorDetails,
                (ICommand)ViewModel.ShowErrorDetails,
                (object)ctx.Input.Exception)
        };

        var popup = new SnackPopup(title, message, icon, action, command, parameter);

        await MopupService.Instance.PushAsync(popup);
        await Task.Delay(5000);

        if (MopupService.Instance.PopupStack.Contains(popup))
        {
            await MopupService.Instance.RemovePageAsync(popup);
        }

        ctx.SetOutput(Unit.Default);
    }
}
