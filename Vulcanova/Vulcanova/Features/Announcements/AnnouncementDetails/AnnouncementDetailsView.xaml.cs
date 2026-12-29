using Microsoft.Maui.Controls;
using Prism.Navigation;

namespace Vulcanova.Features.Announcements.AnnouncementDetails;

public partial class AnnouncementDetailsView : INavigationAware
{
    public static readonly BindableProperty AnnouncementProperty =
        BindableProperty.Create(nameof(Announcement), typeof(Announcement), typeof(AnnouncementDetailsView));

    public AnnouncementDetailsView()
    {
        InitializeComponent();
    }

    public Announcement Announcement
    {
        get => (Announcement)GetValue(AnnouncementProperty);
        set => SetValue(AnnouncementProperty, value);
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        Announcement = (Announcement)parameters[nameof(Announcement)];
    }
}
