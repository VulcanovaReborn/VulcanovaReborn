using System;
using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI;

namespace Vulcanova.Features.Settings;

public partial class SettingsView
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void OnThemeTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenThemePicker);

    private void OnProfilePhotoTapped(object sender, EventArgs e)
        => Execute(vm => vm.ChangeProfilePhoto);

    private void OnValueOfPlusTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenValueOfPlusPicker);

    private void OnValueOfMinusTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenValueOfMinusPicker);

    private void OnAnalyticsTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenAnalytics);

    private void OnNetworkDebuggingTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenHttpTrafficLogger);

    private void OnDiscordTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenDiscordServer);

    private void OnDonationTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenDonationPage);

    private void OnAboutTapped(object sender, EventArgs e)
        => Execute(vm => vm.OpenAboutPage);

    private void Execute<TResult>(Func<SettingsViewModel, ReactiveCommand<Unit, TResult>> commandSelector)
    {
        if (BindingContext is not SettingsViewModel vm)
        {
            return;
        }

        commandSelector(vm).Execute(Unit.Default).Subscribe(_ => { }, _ => { });
    }
}