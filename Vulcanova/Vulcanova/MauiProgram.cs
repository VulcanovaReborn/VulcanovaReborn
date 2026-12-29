using System;
using System.Net.Http;
using System.Threading.Tasks;
using CommunityToolkit.Maui;
using LiteDB.Async;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Mopups.Hosting;
using Prism;
using Prism.Ioc;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.Builder;
using Sharpnado.Tabs;
using Vulcanova.Core.Data;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Layout;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Core.Mapping;
using Vulcanova.Core.NativeWidgets;
using Vulcanova.Core.Rx;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Announcements;
using Vulcanova.Features.Attendance;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Features.Exams;
using Vulcanova.Features.Grades;
using Vulcanova.Features.Homework;
using Vulcanova.Features.LuckyNumber;
using Vulcanova.Features.Meetings;
using Vulcanova.Features.Messages;
using Vulcanova.Features.Notes;
using Vulcanova.Features.Notices;
using Vulcanova.Features.School;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Settings.HttpTrafficLogger;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Shared.Sharing;
using Vulcanova.Features.Timetable;
using ZXing.Net.Maui.Controls;
#if ANDROID
using Android.Content.Res;
using Microsoft.Maui.Platform;
using Vulcanova.Platforms.Android;
#elif IOS
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;
using Vulcanova.Platforms.iOS;
#endif

namespace Vulcanova;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureMopups()
            .UseSharpnadoTabs(false)
            .UseBarcodeReader()
#if IOS
            .ConfigureMauiHandlers(handlers => handlers.AddHandler<HtmlLabel, HtmlLabelHandler>())
#endif
            .UsePrism(prism =>
            {
                prism
                    .RegisterTypes(RegisterTypes)
                    .OnInitialized(container =>
                    {
                        var errorReporter = new Lazy<ErrorReporter>(() => container.Resolve<ErrorReporter>());
                        RxAppBuilder.CreateReactiveUIBuilder()
                            .WithMaui()
                            .WithExceptionHandler(new ReactiveExceptionHandler(errorReporter))
                            .BuildApp();

                        errorReporter.Value.ReportUnhandledExceptions();

                        Uonet.Config.HttpClient = new HttpClient(LoggingHttpMessageHandler.Instance);

                        if (Application.Current is App app)
                        {
                            app.InitializePrismServices(container);
                        }

                        var widgetUpdateDispatcher = container.Resolve<NativeWidgetUpdateDispatcher>();
                        widgetUpdateDispatcher.Setup();
                    })
                    .CreateWindow((container, navigationService) =>
                    {
                        var settings = container.Resolve<AppSettings>();

                        if (Application.Current is App app)
                        {
                            app.FollowThemeSetting(settings);
                        }

                        var db = container.Resolve<LiteDatabaseAsync>();
                        var activeAccount = db.UnderlyingDatabase.GetCollection<Account>().FindOne(x => x.IsActive);

                        string uri;
                        if (activeAccount != null)
                        {
                            var ctx = container.Resolve<AccountContext>();
                            ctx.Account = activeAccount;
                            settings.IsAnalyticsIntroduced = true;

                            uri = "/MainNavigationPage/HomeTabbedPage";
                        }
                        else
                        {
                            uri = "/OnboardingNavigationPage/IntroView";
                        }

                        _ = container.Resolve<InstallReporter>().ReportAsync();
                        _ = container.Resolve<ErrorReporter>().SendWaitingAsync();

                        return navigationService.NavigateAsync(uri).ContinueWith(task =>
                        {
                            if (task.IsFaulted)
                            {
                                System.Console.Error.WriteLine($"CreateWindow exception: {task.Exception}");
                            }
                            else if (!task.Result.Success)
                            {
                                System.Console.Error.WriteLine($"Prism initial navigation failed: {task.Result.Exception}");
                            }
                        }, TaskContinuationOptions.ExecuteSynchronously);
                    });
            });

        ConfigurePlatformHandlers();

        return builder.Build();
    }

    private static void RegisterTypes(IContainerRegistry containerRegistry)
    {
#if ANDROID
        containerRegistry.RegisterSingleton<ISheetPopper, SheetPopper>();
#elif IOS
        containerRegistry.RegisterSingleton<ISheetPopper, SheetPopper>();
        containerRegistry.RegisterSingleton<INativeWidgetProxy, NativeWidgetProxy>();
#endif

        containerRegistry.RegisterLiteDb();
        containerRegistry.RegisterAutoMapper();
        containerRegistry.RegisterLayout();
        containerRegistry.RegisterNativeWidgetsCommunication();

        containerRegistry.RegisterAuth();
        containerRegistry.RegisterLuckyNumber();
        containerRegistry.RegisterGrades();
        containerRegistry.RegisterTimetable();
        containerRegistry.RegisterAttendance();
        containerRegistry.RegisterExams();
        containerRegistry.RegisterHomework();
        containerRegistry.RegisterCustomEntries();
        containerRegistry.RegisterMessages();
        containerRegistry.Register<ImageSharer>();
        containerRegistry.RegisterNotes();
        containerRegistry.RegisterNotices();
        containerRegistry.RegisterAnalytics();
        containerRegistry.RegisterAnnouncements();
        containerRegistry.RegisterMeetings();
        containerRegistry.RegisterSchool();
        containerRegistry.RegisterSettings();
        containerRegistry.RegisterUonet();
        containerRegistry.RegisterJournal();
    }

    private static void ConfigurePlatformHandlers()
    {
#if ANDROID
        EntryHandler.Mapper.AppendToMapping("VulcanovaEntryTint", (handler, view) =>
        {
            if (view is Entry entry && handler.PlatformView != null)
            {
                var accent = handler.PlatformView.Context?.Resources?.GetColor(
                    Resource.Color.colorAccent,
                    handler.PlatformView.Context.Theme);

                var color = entry.IsFocused && accent.HasValue
                    ? accent.Value
                    : entry.TextColor.ToPlatform();

                handler.PlatformView.BackgroundTintList = ColorStateList.ValueOf(color);
            }
        });
#elif IOS
        EntryHandler.Mapper.AppendToMapping("VulcanovaBorderlessEntry", (handler, view) =>
        {
            if (view is Entry entry && handler.PlatformView != null && BorderlessEntry.GetIsBorderless(entry))
            {
                handler.PlatformView.BorderStyle = UITextBorderStyle.None;
            }
        });

        ScrollViewHandler.Mapper.AppendToMapping("VulcanovaScrollViewInsets", (handler, _) =>
        {
            if (handler.PlatformView != null)
            {
                handler.PlatformView.ContentInsetAdjustmentBehavior = UIScrollViewContentInsetAdjustmentBehavior.Never;
            }
        });

        // MAUI themes only the root view controller, which leaves sheets, alerts and share sheets on the system theme
        // and is not always undone when the app returns to it.
        WindowHandler.Mapper.AppendToMapping(nameof(Application.UserAppTheme), (handler, _) =>
        {
            handler.PlatformView.OverrideUserInterfaceStyle = Application.Current?.UserAppTheme switch
            {
                AppTheme.Light => UIUserInterfaceStyle.Light,
                AppTheme.Dark => UIUserInterfaceStyle.Dark,
                _ => UIUserInterfaceStyle.Unspecified
            };

            if (handler.PlatformView.RootViewController is { } rootViewController)
            {
                rootViewController.OverrideUserInterfaceStyle = UIUserInterfaceStyle.Unspecified;
            }
        });

        EditorHandler.Mapper.AppendToMapping("VulcanovaKeyboardNotifyingEditor", (handler, view) =>
        {
            if (view is not KeyboardNotifyingEditor editor || handler.PlatformView == null)
            {
                return;
            }

            NSObject willShowObserver = null;
            NSObject didShowObserver = null;

            willShowObserver = UIKeyboard.Notifications.ObserveWillShow((_, _) => editor.OnKeyboardWillShow());
            didShowObserver = UIKeyboard.Notifications.ObserveDidShow((_, _) => editor.OnKeyboardDidShow());

            editor.HandlerChanging += (_, args) =>
            {
                if (args.NewHandler == null)
                {
                    willShowObserver?.Dispose();
                    didShowObserver?.Dispose();
                }
            };
        });
#endif
    }
}
