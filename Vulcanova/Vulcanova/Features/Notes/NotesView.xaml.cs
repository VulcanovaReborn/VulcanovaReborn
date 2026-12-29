using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using ReactiveUI;
using Vulcanova.Core.Rx;

namespace Vulcanova.Features.Notes;

public partial class NotesView
{
    private CompositeDisposable _bindings;

    public NotesView()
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

        this.OneWayBind(ViewModel, vm => vm.CurrentPeriodEntries, v => v.EntriesList.ItemsSource)
            .DisposeWith(_bindings);

        this.WhenAnyObservable(v => v.ViewModel.GetNotesEntries.IsExecuting)
            .Select(v => !v)
            .BindTo(NoElementsView, x => x.IsVisible)
            .DisposeWith(_bindings);

        this.BindForceRefresh(RefreshView, v => v.ViewModel.GetNotesEntries)
            .DisposeWith(_bindings);

        this.Bind(ViewModel, vm => vm.SelectedPeriod, v => v.PeriodPicker.SelectedPeriod)
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.Periods, v => v.PeriodPicker.Periods)
            .DisposeWith(_bindings);
    }
}
