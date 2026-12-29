using System;
using System.Collections.Generic;
using System.Linq;
using CoreFoundation;
using UIKit;

namespace Vulcanova.Platforms.iOS;

public sealed class PageSwipeRecognizer : UIPanGestureRecognizer
{
    private const double PagingDistance = 40;
    private const double FlickDistance = 10;
    private const double FlickVelocity = 300;

    private readonly WeakReference<Action<int>> _changePage;
    private bool _hasChangedPage;

    private PageSwipeRecognizer(Action<int> changePage)
    {
        _changePage = new WeakReference<Action<int>>(changePage);

        CancelsTouchesInView = false;
        MaximumNumberOfTouches = 1;
        ShouldRecognizeSimultaneously = (_, other) => other is not UITapGestureRecognizer;
        ShouldReceiveTouch = (_, _) =>
        {
            IgnoreCurrentTouchInBackSwipes();
            return true;
        };
        AddTarget(OnPanned);
    }

    public static void Attach(UIView view, Action<int> changePage)
    {
        if (view != null && view.GestureRecognizers?.OfType<PageSwipeRecognizer>().Any() != true)
        {
            view.AddGestureRecognizer(new PageSwipeRecognizer(changePage));
        }
    }

    private void OnPanned()
    {
        if (State == UIGestureRecognizerState.Began)
        {
            _hasChangedPage = false;
        }

        if (_hasChangedPage || State is not (UIGestureRecognizerState.Began or UIGestureRecognizerState.Changed or UIGestureRecognizerState.Ended))
        {
            return;
        }

        var translation = TranslationInView(View);
        var velocity = VelocityInView(View);
        var distance = Math.Abs(translation.X);

        var isFlick = State == UIGestureRecognizerState.Ended
                      && distance >= FlickDistance
                      && Math.Abs(velocity.X) >= FlickVelocity
                      && Math.Sign(velocity.X) == Math.Sign(translation.X);

        if (distance > Math.Abs(translation.Y) && (distance >= PagingDistance || isFlick)
            && _changePage.TryGetTarget(out var changePage))
        {
            _hasChangedPage = true;
            changePage(translation.X < 0 ? 1 : -1);
        }
    }

    // A failure requirement is not enough: UIKit lets the back swipe win when the touch starts at the screen edge.
    private void IgnoreCurrentTouchInBackSwipes()
    {
        var backSwipes = GetBackSwipes().Where(x => x.Enabled).ToArray();

        foreach (var backSwipe in backSwipes)
        {
            backSwipe.Enabled = false;
        }

        DispatchQueue.MainQueue.DispatchAsync(() =>
        {
            foreach (var backSwipe in backSwipes)
            {
                backSwipe.Enabled = true;
            }
        });
    }

    private IEnumerable<UIGestureRecognizer> GetBackSwipes()
    {
        for (var responder = View?.NextResponder; responder != null; responder = responder.NextResponder)
        {
            if (responder is not UINavigationController navigation)
            {
                continue;
            }

            if (navigation.InteractivePopGestureRecognizer is { } edgeSwipe)
            {
                yield return edgeSwipe;
            }

            if (OperatingSystem.IsIOSVersionAtLeast(26) && navigation.InteractiveContentPopGestureRecognizer is { } contentSwipe)
            {
                yield return contentSwipe;
            }
        }
    }
}
