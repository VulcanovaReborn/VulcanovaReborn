using System.Reactive.Disposables;
using ReactiveUI;

namespace Vulcanova.Features.Settings.HttpTrafficLogger;

public partial class HttpTrafficLoggerView
{
    public HttpTrafficLoggerView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.OneWayBind(ViewModel, vm => vm.LogEntries, v => v.TrafficView.ItemsSource)
                .DisposeWith(disposable);
        });
    }
}