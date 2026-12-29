using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Platform;
using UIKit;
using Vulcanova.Core.Layout;
using Vulcanova.Core.Layout.PlatformSpecific.iOS;

namespace Vulcanova.Platforms.iOS;

public class SheetPopper : ISheetPopper
{
    public event EventHandler<SheetEventArgs> SheetWillDisappear;
    public event EventHandler<SheetEventArgs> SheetDisappeared;

    public Page DisplayedSheet => _openSheets.LastOrDefault()?.Page;

    private readonly List<OpenSheet> _openSheets = [];

    public void PushSheet(Page page)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var mauiContext = Application.Current?.Handler?.MauiContext;
            if (mauiContext == null)
            {
                return;
            }

            // Theme changes reach a page only through its parent.
            page.Parent = Application.Current.Windows.FirstOrDefault();

            var contentController = page.ToUIViewController(mauiContext);
            var wrapper = new DismissNotifyingUIController(contentController);
            UIViewController rootController = wrapper;
            var openSheet = new OpenSheet(page, rootController);

            if ((bool)page.GetValue(Sheet.HasCloseButtonProperty))
            {
                var closeButton = UIButton.FromType(UIButtonType.Close);
                closeButton.TranslatesAutoresizingMaskIntoConstraints = false;
                closeButton.TouchUpInside += (_, _) => Close(openSheet);
                wrapper.View.AddSubview(closeButton);
                NSLayoutConstraint.ActivateConstraints(new[]
                {
                    closeButton.TopAnchor.ConstraintEqualTo(wrapper.View.SafeAreaLayoutGuide.TopAnchor, 18),
                    closeButton.TrailingAnchor.ConstraintEqualTo(wrapper.View.SafeAreaLayoutGuide.TrailingAnchor, -21),
                    closeButton.WidthAnchor.ConstraintEqualTo(32),
                    closeButton.HeightAnchor.ConstraintEqualTo(32)
                });
            }

            if (rootController.SheetPresentationController != null)
            {
                var detents = new List<UISheetPresentationControllerDetent>();

                var height = Sheet.GetHeight(page);

                if (height > 0 && OperatingSystem.IsIOSVersionAtLeast(16))
                {
                    detents.Add(UISheetPresentationControllerDetent.Create("fixedHeight", _ => (nfloat)height));
                }
                else
                {
                    if ((bool)page.GetValue(Sheet.MediumDetentProperty))
                    {
                        detents.Add(UISheetPresentationControllerDetent.CreateMediumDetent());
                    }

                    if ((bool)page.GetValue(Sheet.LargeDetentProperty))
                    {
                        detents.Add(UISheetPresentationControllerDetent.CreateLargeDetent());
                    }
                }

                if (detents.Count > 0)
                {
                    rootController.SheetPresentationController.Detents = detents.ToArray();
                }

                rootController.SheetPresentationController.PrefersGrabberVisible =
                    (bool)page.GetValue(Sheet.PrefersGrabberVisibleProperty);

                rootController.SheetPresentationController.PrefersScrollingExpandsWhenScrolledToEdge =
                    (bool)page.GetValue(Sheet.PrefersScrollingExpandsWhenScrolledToEdgeProperty);
            }

            wrapper.WillDisappear += (s, _) =>
            {
                if (_openSheets.Contains(openSheet))
                {
                    SheetWillDisappear?.Invoke(s, new SheetEventArgs(page));
                }
            };

            wrapper.DidDisappear += (_, _) => NotifyDisappeared(openSheet);

            UiHelper.GetTopViewController()?.PresentViewController(rootController, true, null);

            _openSheets.Add(openSheet);
        });
    }

    public void PopSheet()
    {
        var openSheet = _openSheets.LastOrDefault()
            ?? throw new InvalidOperationException("No sheet is being displayed");

        MainThread.BeginInvokeOnMainThread(() => Close(openSheet));
    }

    public Task PopSheetAsync()
    {
        if (_openSheets.Count == 0)
        {
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource();
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var closedSheets = _openSheets.AsEnumerable().Reverse().ToArray();
            var presentingController = closedSheets.LastOrDefault()?.Controller.PresentingViewController;

            if (presentingController == null)
            {
                NotifyAllDisappeared();
                return;
            }

            presentingController.DismissViewController(true, NotifyAllDisappeared);

            void NotifyAllDisappeared()
            {
                foreach (var openSheet in closedSheets)
                {
                    NotifyDisappeared(openSheet);
                }

                tcs.TrySetResult();
            }
        });
        return tcs.Task;
    }

    private void Close(OpenSheet openSheet) =>
        openSheet.Controller.DismissViewController(true, () => NotifyDisappeared(openSheet));

    private void NotifyDisappeared(OpenSheet openSheet)
    {
        if (!_openSheets.Remove(openSheet))
        {
            return;
        }

        SheetDisappeared?.Invoke(this, new SheetEventArgs(openSheet.Page));
        openSheet.Page.Parent = null;
    }

    private sealed record OpenSheet(Page Page, UIViewController Controller);
}
