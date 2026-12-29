using System.Linq;
using Foundation;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using UIKit;
using Vulcanova.Core.NativeWidgets;

namespace Vulcanova;

[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
    public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        base.WillConnect(scene, session, connectionOptions);

        OpenWidgetLink(connectionOptions.UrlContexts);
    }

    public override bool OpenUrl(UIScene scene, NSSet<UIOpenUrlContext> urlContexts) =>
        OpenWidgetLink(urlContexts) || base.OpenUrl(scene, urlContexts);

    private static bool OpenWidgetLink(NSSet<UIOpenUrlContext> urlContexts)
    {
        var url = urlContexts?.ToArray().Select(x => x.Url).FirstOrDefault(x => x.Scheme == "widget-deeplink");

        INativeWidgetProxy.NativeWidget? widget = url?.Host switch
        {
            "timetable" => INativeWidgetProxy.NativeWidget.Timetable,
            "attendance" => INativeWidgetProxy.NativeWidget.AttendanceStats,
            _ => null
        };

        if (widget is null || Application.Current is not App app)
        {
            return false;
        }

        app.OnWidgetInteraction(widget.Value);

        return true;
    }
}
