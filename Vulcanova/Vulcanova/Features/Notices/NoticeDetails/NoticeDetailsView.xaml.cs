using Microsoft.Maui.Controls;
using Prism.Navigation;

namespace Vulcanova.Features.Notices.NoticeDetails;

public partial class NoticeDetailsView : INavigationAware
{
    public static readonly BindableProperty NoticeProperty =
        BindableProperty.Create(nameof(Notice), typeof(Notice), typeof(NoticeDetailsView));

    public NoticeDetailsView()
    {
        InitializeComponent();
    }

    public Notice Notice
    {
        get => (Notice)GetValue(NoticeProperty);
        set => SetValue(NoticeProperty, value);
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        Notice = (Notice)parameters[nameof(Notice)];
    }
}
