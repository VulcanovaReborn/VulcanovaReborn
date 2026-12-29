using System.Reactive.Disposables;
using ReactiveUI;

namespace Vulcanova.Features.Auth.FebeSigningIn;

public partial class FebeSignInView
{
    public FebeSignInView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.BindCommand(ViewModel, vm => vm.SignIn, v => v.SignInButton)
                .DisposeWith(disposable);

            this.WhenAnyObservable(v => v.ViewModel.SignIn.IsExecuting)
                .BindTo(LoadingIndicator, x => x.IsRunning)
                .DisposeWith(disposable);
        });
    }
}
