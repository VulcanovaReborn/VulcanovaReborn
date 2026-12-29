using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Core.Layout;
using Vulcanova.Core.Rx;
using Vulcanova.Uonet.Api.MessageBox;

namespace Vulcanova.Features.Messages;

public partial class MessagesView
{
    private CompositeDisposable _bindings;

    public MessagesView()
    {
        InitializeComponent();

#if IOS
        MessageList.HandlerChanged += (_, _) =>
        {
            if (MessageList.Handler?.PlatformView is UIKit.UIView view
                && view.Subviews.OfType<UIKit.UICollectionView>().FirstOrDefault() is { } list)
            {
                list.KeyboardDismissMode = UIKit.UIScrollViewKeyboardDismissMode.OnDrag;
            }
        };

        var outsideTap = new UIKit.UITapGestureRecognizer(() => SearchField.Unfocus())
        {
            CancelsTouchesInView = false,
            ShouldRecognizeSimultaneously = (_, _) => true,
            ShouldReceiveTouch = (_, touch) =>
                SearchField.Handler?.PlatformView is UIKit.UIView field && touch.View?.IsDescendantOfView(field) != true
        };

        SearchField.Focused += (_, _) =>
            (SearchField.Handler?.PlatformView as UIKit.UIView)?.Window?.AddGestureRecognizer(outsideTap);

        SearchField.Unfocused += (_, _) =>
        {
            outsideTap.View?.RemoveGestureRecognizer(outsideTap);
            (SearchField.Handler?.PlatformView as UIKit.UISearchBar)?.SetShowsCancelButton(false, true);
        };
#endif
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        _bindings?.Dispose();
        _bindings = null;

        if (ViewModel == null)
        {
            return;
        }

        _bindings = new CompositeDisposable();

        this.Bind(ViewModel, vm => vm.SelectedFolder, v => v.TabHost.SelectedIndex,
                viewToVmConverter: i => (MessageBoxFolder)(i + 1),
                vmToViewConverter: folder => (int)(folder - 1))
            .DisposeWith(_bindings);

        this.BindForceRefresh(RefreshView, v => v.ViewModel.LoadMessages, true)
            .DisposeWith(_bindings);

        this.OneWayBind(ViewModel, vm => vm.ShowMessageComposer, v => v.NewMessageButton.Command)
            .DisposeWith(_bindings);

        if (Application.Current?.Windows.FirstOrDefault()?.Page is NavigationPage { CurrentPage: HomeTabbedPage { CurrentPage: null } page })
        {
            page.CurrentPage = this;
        }
    }
}
