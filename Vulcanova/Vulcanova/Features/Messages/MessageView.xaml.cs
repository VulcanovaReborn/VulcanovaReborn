using System;
using System.Reactive.Disposables;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using Vulcanova.Resources;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Messages;

public partial class MessageView : IInitializeAsync
{
    private readonly ToolbarItem _replyItem;
    private readonly ToolbarItem _trashItem;

    public MessageView()
    {
        InitializeComponent();

        _replyItem = new ToolbarItem
        {
            Text = Strings.MessageReplyButton
        };

        _trashItem = new ToolbarItem
        {
            Text = Strings.MessageMoveToTrash,
#if IOS
            IconImageSource = "trash-outline.png"
#endif
        };

        this.WhenActivated(disposable =>
        {
            this.OneWayBind(ViewModel, vm => vm.Reply, v => v._replyItem.Command)
                .DisposeWith(disposable);

            this.OneWayBind(ViewModel, vm => vm.MoveToTrash, v => v._trashItem.Command)
                .DisposeWith(disposable);

            ViewModel.Reply.CanExecute
                .Subscribe(canReply => ShowToolbarItem(_replyItem, canReply))
                .DisposeWith(disposable);

            this.WhenAnyValue(v => v.ViewModel.CanMoveToTrash)
                .Subscribe(canMove => ShowToolbarItem(_trashItem, canMove))
                .DisposeWith(disposable);
        });
    }

    // Set ToolbarItems visibility as soon as the page is initialized: the WhenActivated action declared above
    // will be called a little bit later than InitializeAsync and we want to avoid having the toolbar item appear
    // with a delay. The command is still bound in WhenActivated.
    public Task InitializeAsync(INavigationParameters parameters)
    {
        ShowToolbarItem(_trashItem, ViewModel!.CanMoveToTrash);
        ShowToolbarItem(_replyItem, ViewModel.CanReply);
        return Task.CompletedTask;
    }

    private void ShowToolbarItem(ToolbarItem item, bool isVisible)
    {
        if (isVisible && !ToolbarItems.Contains(item))
        {
            ToolbarItems.Add(item);
        }
        else if (!isVisible)
        {
            ToolbarItems.Remove(item);
        }
    }
}
