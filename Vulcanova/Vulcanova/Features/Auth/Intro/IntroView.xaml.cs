using System.Reactive.Disposables;
using ReactiveUI;

namespace Vulcanova.Features.Auth.Intro;

public partial class IntroView
{
    public IntroView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.BindCommand(ViewModel, x => x.AddAccount, x => x.AddAccountButton)
                .DisposeWith(disposable);

            this.OneWayBind(ViewModel, x => x.OpenProjectWebsite, x => x.ProjectWebsiteTapRecognizer.Command)
                .DisposeWith(disposable);
        });
    }
}