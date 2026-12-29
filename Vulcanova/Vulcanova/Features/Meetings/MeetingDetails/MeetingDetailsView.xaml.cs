using Microsoft.Maui.Controls;
using Prism.Navigation;

namespace Vulcanova.Features.Meetings.MeetingDetails;

public partial class MeetingDetailsView : INavigationAware
{
    public static readonly BindableProperty MeetingProperty =
        BindableProperty.Create(nameof(Meeting), typeof(Meeting), typeof(MeetingDetailsView));

    public MeetingDetailsView()
    {
        InitializeComponent();
    }

    public Meeting Meeting
    {
        get => (Meeting)GetValue(MeetingProperty);
        set => SetValue(MeetingProperty, value);
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        Meeting = (Meeting)parameters[nameof(Meeting)];
    }
}
