using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Core.Rx;

namespace Vulcanova.Features.Homework;

public partial class HomeworkView
{
    private CompositeDisposable _bindings;

    public HomeworkView()
    {
        InitializeComponent();

#if IOS
        NavigationPage.SetTitleView(this, null);
#endif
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

        this.Bind(ViewModel, vm => vm.SelectedDay, v => v.Calendar.SelectedDate)
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.CurrentWeekEntries, v => v.EntriesList.ItemsSource,
                ex => ex?.GroupBy(x => x.Deadline)
                    .OrderBy(g => g.Key)
                    .Select(g => new HomeworkGroup(g.Key, g.ToList())))
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.Entries, v => v.Calendar.Highlights,
                entries => entries?.Select(e => e.Deadline))
            .DisposeWith(_bindings);

        this.WhenAnyObservable(v => v.ViewModel.GetHomeworkEntries.IsExecuting)
            .Select(v => !v)
            .BindTo(NoElementsView, x => x.IsVisible)
            .DisposeWith(_bindings);

        this.BindForceRefresh(RefreshView, v => v.ViewModel.GetHomeworkEntries)
            .DisposeWith(_bindings);
    }
}
