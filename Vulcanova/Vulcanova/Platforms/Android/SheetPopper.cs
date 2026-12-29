using System;
using System.Threading.Tasks;
using Android.Content;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Platform;
using Vulcanova.Core.Layout;

namespace Vulcanova.Platforms.Android;

public class SheetPopper : ISheetPopper
{
    public event EventHandler<SheetEventArgs> SheetWillDisappear;
    public event EventHandler<SheetEventArgs> SheetDisappeared;

    public Page DisplayedSheet { get; private set; }

    internal static Context Context { get; set; }

    private DismissNotifyingBottomSheetDialog _dialog;

    public void PushSheet(Page page)
    {
        var mauiContext = Application.Current?.Handler?.MauiContext;
        if (mauiContext == null || Context == null)
        {
            return;
        }

        var nativeView = page.ToPlatform(mauiContext);

        _dialog = new DismissNotifyingBottomSheetDialog(Context);
        _dialog.SetContentView(nativeView);

        _dialog.WillDismiss += (s, _) =>
        {
            if (DisplayedSheet != null)
            {
                SheetWillDisappear?.Invoke(s, new SheetEventArgs(DisplayedSheet));
            }
        };

        _dialog.DidDismiss += (s, _) =>
        {
            if (DisplayedSheet != null)
            {
                SheetDisappeared?.Invoke(s, new SheetEventArgs(DisplayedSheet));
            }

            DisplayedSheet = null;
        };

        DisplayedSheet = page;
        _dialog.Show();
    }

    public void PopSheet()
    {
        if (DisplayedSheet == null)
        {
            throw new InvalidOperationException("No sheet is being displayed");
        }

        MainThread.BeginInvokeOnMainThread(() => _dialog?.Dismiss());
    }

    public Task PopSheetAsync()
    {
        if (DisplayedSheet == null)
        {
            return Task.CompletedTask;
        }

        return MainThread.InvokeOnMainThreadAsync(() => _dialog?.Dismiss());
    }
}
