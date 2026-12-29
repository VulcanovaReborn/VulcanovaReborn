using System;
using System.Reactive.Disposables;
using ReactiveUI;

namespace Vulcanova.Features.Auth.ProviderSigningIn;

public partial class ProviderSignInView
{
    public ProviderSignInView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.BindCommand(ViewModel, vm => vm.SignIn, v => v.SignInButton)
                .DisposeWith(disposable);

            this.WhenAnyObservable(v => v.ViewModel.SignIn.IsExecuting)
                .BindTo(LoadingIndicator, x => x.IsRunning)
                .DisposeWith(disposable);

            this.WhenAnyObservable(v => v.ViewModel.SelectAddress)
                .Subscribe(_ => FormScrollView.ScrollToAsync(0, 0, animated: true))
                .DisposeWith(disposable);
        });
    }
}
