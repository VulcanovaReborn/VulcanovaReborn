using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Windows.Input;
using ReactiveUI;
using Vulcanova.Core.Layout;
using Vulcanova.Resources;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Auth.AccountPicker;

public partial class AccountAwarePageTitleView
{
    public static readonly BindableProperty ActionIconProperty =
        BindableProperty.Create(nameof(ActionIcon), typeof(string), typeof(AccountAwarePageTitleView),
            propertyChanged: (view, _, icon) =>
                ((AccountAwarePageTitleView)view).ActionButton.IsVisible = !string.IsNullOrEmpty((string)icon));

    public string ActionIcon
    {
        get => (string)GetValue(ActionIconProperty);
        set => SetValue(ActionIconProperty, value);
    }

    public static readonly BindableProperty ActionDescriptionProperty =
        BindableProperty.Create(nameof(ActionDescription), typeof(string), typeof(AccountAwarePageTitleView));

    public string ActionDescription
    {
        get => (string)GetValue(ActionDescriptionProperty);
        set => SetValue(ActionDescriptionProperty, value);
    }

    public static readonly BindableProperty ActionCommandProperty =
        BindableProperty.Create(nameof(ActionCommand), typeof(ICommand), typeof(AccountAwarePageTitleView));

    public ICommand ActionCommand
    {
        get => (ICommand)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public bool IsGreetingVisible
    {
        get => GreetingLabel.IsVisible;
        set
        {
            GreetingLabel.IsVisible = value;
            TitleLabel.IsVisible = !value;
        }
    }

    public AccountAwarePageTitleView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.WhenAnyValue(v => v.ViewModel)
                .WhereNotNull()
                .Subscribe(_ =>
                {
                    var navigation = Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
                    var currentPage = navigation?.NavigationStack.LastOrDefault();

                    TitleLabel.Text = currentPage switch
                    {
                        HomeTabbedPage { CurrentPage: NavigationPage tab } => tab.CurrentPage?.Title,
                        HomeTabbedPage p => p.CurrentPage?.Title,
                        _ => currentPage?.Title
                    };
                })
                .DisposeWith(disposable);
            
            // ReactiveUI binding API seems not to be working here on iOS in Release mode for some reason:
            // PropertyBinderImplementation: v.AvatarView.Text Binding received an Exception! - System.ArgumentException: Set Method not found for 'Text'
            // Workaround with standard Subscribe(...) applied:
            this.WhenAnyValue(v => v.ViewModel.Account)
                .WhereNotNull()
                .Subscribe(account =>
                {
                    AvatarView.IsVisible = true;
                    AvatarView.Text = account.Pupil.Initials;
                    GreetingLabel.Text = string.Format(Strings.DashboardGreeting, account.Pupil.GivenName);
                })
                .DisposeWith(disposable);

            this.WhenAnyValue(v => v.ViewModel.ProfilePhoto)
                .Subscribe(photo => AvatarView.ImageSource = photo == null ? null : ImageSource.FromFile(photo))
                .DisposeWith(disposable);

            this.BindCommand(ViewModel, vm => vm.ShowAccountsDialog, v => v.AvatarTapRecognizer)
                .DisposeWith(disposable);
        });
    }
}