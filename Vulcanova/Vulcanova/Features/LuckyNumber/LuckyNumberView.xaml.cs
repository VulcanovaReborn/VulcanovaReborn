using System;
using System.Reactive;
using System.Reactive.Linq;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Resources;

namespace Vulcanova.Features.LuckyNumber;

public partial class LuckyNumberView
{
    private IDisposable _viewModelSubscription;

    public LuckyNumberView()
    {
        InitializeComponent();

#if IOS
        NavigationPage.SetTitleView(this, null);
#endif
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        _viewModelSubscription?.Dispose();
        _viewModelSubscription = null;

        if (ViewModel == null)
        {
            return;
        }

        TitleView.ViewModel = ViewModel.AccountViewModel;

        _viewModelSubscription = ViewModel.WhenAnyValue(vm => vm.LuckyNumber)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(UpdateLuckyNumber);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ViewModel?.GetLuckyNumber?.Execute(Unit.Default).Subscribe(_ => { }, _ => { });
    }

    private void UpdateLuckyNumber(LuckyNumber luckyNumber)
    {
        if (luckyNumber == null)
        {
            LuckyNumberLabel.IsVisible = false;
            NoLuckyNumberLabel.IsVisible = false;
            return;
        }

        var hasLuckyNumber = luckyNumber.Number != 0;
        LuckyNumberLabel.Text = luckyNumber.Number.ToString();
        LuckyNumberLabel.IsVisible = hasLuckyNumber;
        NoLuckyNumberLabel.Text = ViewModel.IsUsedBySchool ? Strings.NoLuckyNumber : Strings.LuckyNumberNotOffered;
        NoLuckyNumberLabel.IsVisible = !hasLuckyNumber;
    }
}
