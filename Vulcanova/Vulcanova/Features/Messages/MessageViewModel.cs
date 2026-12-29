using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Messages.Compose;
using Vulcanova.Features.Shared;
using Vulcanova.Resources;
using Vulcanova.Uonet.Api.MessageBox;
using Microsoft.Maui.ApplicationModel;

namespace Vulcanova.Features.Messages;

public partial class MessageViewModel : ReactiveObject, IInitialize
{
    public ReactiveCommand<string, Unit> OpenAttachment { get; }
    
    public ReactiveCommand<Unit, Unit> ShowSeenByDialog { get; }
    
    public ReactiveCommand<Unit, INavigationResult> Reply { get; }

    public ReactiveCommand<Unit, Unit> MoveToTrash { get; }

    public ReactiveCommand<Unit, Message> LoadContent { get; }

    private readonly ObservableAsPropertyHelper<bool> _isLoadingContent;
    public bool IsLoadingContent => _isLoadingContent?.Value ?? false;
    
    [Reactive]
    public partial Message Message { get; private set; }

    private readonly ObservableAsPropertyHelper<bool> _showReadByControls;
    public bool ShowReadByControls => _showReadByControls?.Value ?? false;

    private readonly ObservableAsPropertyHelper<int> _readBy;
    public int ReadBy => _readBy?.Value ?? 0;
    
    private readonly ObservableAsPropertyHelper<bool> _canReply;
    public bool CanReply => _canReply?.Value ?? false;

    private readonly ObservableAsPropertyHelper<bool> _canMoveToTrash;
    public bool CanMoveToTrash => _canMoveToTrash?.Value ?? false;

    public MessageViewModel(IPageDialogService dialogService, INavigationService navigationService,
        IMessagesService messagesService, AccountContext accountContext, AppSettings appSettings)
    {
        LoadContent = ReactiveCommand.CreateFromTask(async () =>
        {
            var revealsReading = appSettings.DisableReadReceipts
                                 && Message.Folder == MessageBoxFolder.Received
                                 && Message.DateRead == null
                                 && messagesService.LoadingContentMarksAsRead(accountContext.Account);

            if (revealsReading && !await dialogService.DisplayAlertAsync(Strings.MessageReadReceiptTitle,
                    Strings.MessageReadReceiptMessage, Strings.MessageReadReceiptAccept, Strings.CommonCancel))
            {
                return Message;
            }

            return await messagesService.LoadContentAsync(Message);
        });

        LoadContent.Subscribe(message => Message = message);

        _isLoadingContent = LoadContent.IsExecuting.ToProperty(this, vm => vm.IsLoadingContent,
            scheduler: RxSchedulers.MainThreadScheduler);

        OpenAttachment = ReactiveCommand.CreateFromTask(async (string url) =>
        {
            await Browser.OpenAsync(url);

            return Unit.Default;
        });

        ShowSeenByDialog = ReactiveCommand.CreateFromTask(async (Unit _) =>
        {
            var seenByOrderedAlphabetically = Message.Receiver
                .Where(x => x.HasRead == 1)
                .OrderBy(x => x.Name)
                .Select(x => x.Name)
                .ToArray();

            var message = seenByOrderedAlphabetically.Length == 0
                ? Strings.WhoSeenMessageDialogNobodyContent
                : string.Join(Environment.NewLine, seenByOrderedAlphabetically);

            await dialogService.DisplayAlertAsync(Strings.WhoSeenMessageDialogTitle, message, "OK");
        });

        Reply = ReactiveCommand.CreateFromTask(async (Unit _) => await navigationService.NavigateAsync(nameof(ComposeMessageView),
            new NavigationParameters
            {
                { nameof(ComposeMessageViewModel.MessageBoxId), Message.MessageBoxId },
                { "InReplyTo", Message },
                { KnownNavigationParameters.UseModalNavigation, true }
            }), this.WhenAnyValue(vm => vm.Message)
            .WhereNotNull()
            .Select(m => m.Folder == MessageBoxFolder.Received
                         && messagesService.CanReplyToMessages(accountContext.Account))
            .CombineLatest(LoadContent.IsExecuting, (canReply, isLoading) => canReply && !isLoading));

        _canReply = Reply.CanExecute.ToProperty(this, vm => vm.CanReply);

        MoveToTrash = ReactiveCommand.CreateFromTask(async () =>
        {
            if (!await dialogService.DisplayAlertAsync(Strings.MessageMoveToTrashTitle, Message.Subject,
                    Strings.MessageMoveToTrash, Strings.CommonCancel))
            {
                return;
            }

            await messagesService.MoveMessageToTrashAsync(Message);
            await navigationService.GoBackAsync();
        });

        _canMoveToTrash = this.WhenAnyValue(vm => vm.Message)
            .WhereNotNull()
            .Select(m => m.Folder != MessageBoxFolder.Deleted
                         && messagesService.CanMoveMessagesToTrash(accountContext.Account))
            .ToProperty(this, vm => vm.CanMoveToTrash);

        _showReadByControls = this.WhenAnyValue(vm => vm.Message)
            .WhereNotNull()
            .Select(m => m.Folder == MessageBoxFolder.Sent)
            .ToProperty(this, vm => vm.ShowReadByControls);

        _readBy = this.WhenAnyValue(vm => vm.Message)
            .WhereNotNull()
            .Select(m => m.Receiver.Count(c => c.HasRead == 1))
            .ToProperty(this, vm => vm.ReadBy);
    }


    public void Initialize(INavigationParameters parameters)
    {
        Message = (Message) parameters[nameof(Message)];

        if (Message.NeedsContentRefresh)
        {
            LoadContent.Execute().Subscribe(_ => { }, _ => { });
        }
    }
}