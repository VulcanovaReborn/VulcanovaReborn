using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Prism.Common;
using Prism.Ioc;
using Prism.Navigation;
using ReactiveUI;
using Vulcanova.Core.Layout;
using Vulcanova.Core.NativeWidgets;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Attendance;
using Vulcanova.Features.Notices;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Timetable;

namespace Vulcanova;

public partial class App : Application
{
    private Page _previousPage;
    private Type _requestedTab;

    public App()
    {
        InitializeComponent();
    }

    internal void InitializePrismServices(IContainerProvider container)
    {
        var sheetPopper = container.Resolve<ISheetPopper>();
        if (sheetPopper != null)
        {
            sheetPopper.SheetWillDisappear += SheetPopperOnSheetWillDisappear;
            sheetPopper.SheetDisappeared += SheetPopperOnSheetDisappeared;
        }
    }

    internal void FollowThemeSetting(AppSettings settings) =>
        settings.WhenAnyValue(x => x.Theme).Subscribe(theme =>
        {
            // While a theme is forced, MAUI does not notice changes of the system theme.
            ((IApplication)this).ThemeChanged();
            UserAppTheme = theme;

            foreach (var window in Windows)
            {
                window.Handler?.UpdateValue(nameof(UserAppTheme));
            }
        });

    protected override void OnResume()
    {
        base.OnResume();

        var services = IPlatformApplication.Current?.Services;
        services?.GetService<CurrentDay>()?.Update();
        _ = services?.GetService<NoticesService>()?.RefreshAsync();
        _ = services?.GetService<InstallReporter>()?.ReportAsync();
        _ = services?.GetService<ErrorReporter>()?.SendWaitingAsync();
    }

    private void SheetPopperOnSheetDisappeared(object sender, SheetEventArgs e)
    {
        if (SheetPageNavigationService.PageNavigationSource == PageNavigationSource.Device)
        {
            var sheetBelow = (sender as ISheetPopper)?.DisplayedSheet;
            MvvmHelpers.HandleSystemGoBack(e.Sheet, sheetBelow ?? _previousPage);
        }
    }

    private void SheetPopperOnSheetWillDisappear(object sender, SheetEventArgs e)
    {
        if (SheetPageNavigationService.PageNavigationSource == PageNavigationSource.Device)
        {
            var mainPage = Windows.FirstOrDefault()?.Page;
            if (mainPage != null)
            {
                _previousPage = MvvmHelpers.GetOnNavigatedToTarget(e.Sheet, mainPage, true);
            }
        }
    }

    public void OnWidgetInteraction(INativeWidgetProxy.NativeWidget widget)
    {
        _requestedTab = widget switch
        {
            INativeWidgetProxy.NativeWidget.Timetable => typeof(TimetableView),
            INativeWidgetProxy.NativeWidget.AttendanceStats => typeof(AttendanceView),
            _ => null
        };

        if (Windows.FirstOrDefault()?.Page is NavigationPage { RootPage: HomeTabbedPage homePage })
        {
            OpenRequestedTab(homePage);
        }
    }

    internal async void OpenRequestedTab(HomeTabbedPage homePage)
    {
        if (_requestedTab is not { } requestedTab)
        {
            return;
        }

        _requestedTab = null;
        homePage.SelectTab(requestedTab);

        if (IPlatformApplication.Current?.Services.GetService<ISheetPopper>() is { } sheetPopper)
        {
            await sheetPopper.PopSheetAsync();
        }
    }
}
