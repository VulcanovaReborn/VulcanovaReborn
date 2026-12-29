using System;
using UIKit;

namespace Vulcanova.Platforms.iOS;

public class DismissNotifyingUIController : UIViewController
{
    public event EventHandler WillDisappear;
    public event EventHandler DidDisappear;

    private readonly UIViewController _contentController;

    public DismissNotifyingUIController(UIViewController contentController)
    {
        _contentController = contentController;

        View.AddSubview(contentController.View);
        contentController.View.Frame = View.Bounds;
        contentController.View.AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight;
        TransitioningDelegate = contentController.TransitioningDelegate;
        AddChildViewController(contentController);
        contentController.DidMoveToParentViewController(this);
    }

    public override void ViewWillDisappear(bool animated)
    {
        if (NavigationController?.IsBeingDismissed == true || IsBeingDismissed)
        {
            WillDisappear?.Invoke(this, EventArgs.Empty);
        }

        base.ViewWillDisappear(animated);
    }

    public override void ViewDidDisappear(bool animated)
    {
        if (NavigationController?.IsBeingDismissed == true || IsBeingDismissed)
        {
            DidDisappear?.Invoke(this, EventArgs.Empty);
        }

        base.ViewDidDisappear(animated);
    }

    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();
        _contentController.View.Frame = View.Bounds;
    }
}
