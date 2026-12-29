using System;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Vulcanova.Features.Announcements;
using Vulcanova.Features.Exams;
using Vulcanova.Features.Homework;
using Vulcanova.Features.LuckyNumber;
using Vulcanova.Features.Meetings;
using Vulcanova.Features.Messages;
using Vulcanova.Features.Notes;
using Vulcanova.Features.School;
using Vulcanova.Features.Settings;
using Vulcanova.Resources;
#if IOS
using Microsoft.Maui;
using UIKit;
using Vulcanova.Platforms.iOS;
#endif

namespace Vulcanova.Core.Layout;

public partial class HomeTabbedPage
{
    public HomeTabbedPage()
    {
        InitializeComponent();

        Page[] pages =
        {
            new ExamsView(),
            new HomeworkView(),
            new MessagesView(),
            new LuckyNumberView(),
            new NotesView(),
            new AnnouncementsView(),
            new MeetingsView(),
            new SchoolInfoView(),
            new SettingsView()
        };

        foreach (var page in pages)
        {
            var toBeAdded = page;

            if (DeviceInfo.Platform != DevicePlatform.iOS)
            {
                toBeAdded = new NavigationPage(toBeAdded)
                {
                    Title = toBeAdded.Title,
                    IconImageSource = toBeAdded.IconImageSource
                };
            }

            Children.Add(toBeAdded);
        }
    }

    public void SelectTab(Type pageType) =>
        CurrentPage = Children.Single(tab => (tab is NavigationPage navigation ? navigation.RootPage : tab).GetType() == pageType);

    protected override void OnAppearing()
    {
        base.OnAppearing();

        (Application.Current as App)?.OpenRequestedTab(this);
    }

#if IOS
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        if (Handler is IPlatformViewHandler { ViewController: UITabBarController { MoreNavigationController: { } moreController } })
        {
            moreController.View!.TintColor = UiHelper.PrimaryColor;
            moreController.TabBarItem = new UITabBarItem(Strings.MoreTabTitle, UIImage.GetSystemImage("ellipsis"), 0);

            if (moreController.TopViewController != null)
            {
                moreController.TopViewController.NavigationItem.Title = Strings.MoreTabTitle;
            }
        }
    }
#endif
}
