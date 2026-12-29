using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Core.Rx;

namespace Vulcanova.Features.School;

public partial class SchoolInfoView
{
    private CompositeDisposable _bindings;

    public SchoolInfoView()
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

        this.OneWayBind(ViewModel, vm => vm.SchoolInfo.Name, v => v.NameLabel.Text)
            .DisposeWith(_bindings);

        ViewModel.WhenAnyValue(vm => vm.Fields)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(fields => BindableLayout.SetItemsSource(FieldsLayout, fields))
            .DisposeWith(_bindings);

        this.BindForceRefresh(RefreshView, v => v.ViewModel.LoadSchoolInfo)
            .DisposeWith(_bindings);
    }
}
