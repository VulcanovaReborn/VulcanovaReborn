using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using ReactiveUI;
using Vulcanova.Core.Rx;

namespace Vulcanova.Features.Announcements;

public partial class AnnouncementsView
{
    private CompositeDisposable _bindings;

    public AnnouncementsView()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        _bindings?.Dispose();
        _bindings = null;

        if (ViewModel == null)
        {
            return;
        }

        _bindings = new CompositeDisposable();

        this.OneWayBind(ViewModel, vm => vm.AccountViewModel, v => v.TitleView.ViewModel)
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.Entries, v => v.EntriesList.ItemsSource)
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.EmptyListText, v => v.NoElementsLabel.Text)
            .DisposeWith(_bindings);

        this.WhenAnyObservable(v => v.ViewModel.LoadAnnouncements.IsExecuting)
            .Select(isExecuting => !isExecuting)
            .BindTo(NoElementsView, x => x.IsVisible)
            .DisposeWith(_bindings);

        this.BindForceRefresh(RefreshView, v => v.ViewModel.LoadAnnouncements)
            .DisposeWith(_bindings);
    }
}
