using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Data;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Messages.Compose;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api.MessageBox;

namespace Vulcanova.Features.Messages;

public partial class MessagesViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IEnumerable<MessageBox>> LoadBoxes { get; }
    
    public ReactiveCommand<bool, IEnumerable<Message>> LoadMessages { get; }
    
    public ReactiveCommand<Unit, INavigationResult> ShowMessageComposer { get; }

    public ReactiveCommand<AccountEntityId<Guid>, Unit> ShowMessage { get; }

    private readonly ObservableAsPropertyHelper<IEnumerable<MessageBox>> _messageBoxes;
    public IEnumerable<MessageBox> MessageBoxes => _messageBoxes?.Value;
    
    [Reactive]
    public partial MessageBox CurrentBox { get; private set; }
    
    private readonly ObservableAsPropertyHelper<IEnumerable<Message>> _messages;
    public IEnumerable<Message> Messages => _messages?.Value;

    private readonly ObservableAsPropertyHelper<IEnumerable<Message>> _displayedMessages;
    public IEnumerable<Message> DisplayedMessages => _displayedMessages?.Value;

    private readonly ObservableAsPropertyHelper<bool> _hasNoResults;
    public bool HasNoResults => _hasNoResults?.Value ?? false;

    [Reactive]
    public partial string SearchText { get; set; }

    private readonly ObservableAsPropertyHelper<bool> _canComposeMessages;
    public bool CanComposeMessages => _canComposeMessages?.Value ?? false;

    [Reactive]
    public partial MessageBoxFolder SelectedFolder { get; set; } = MessageBoxFolder.Received;

    public MessagesViewModel(
        INavigationService navigationService,
        IMessageBoxesService messageBoxesService,
        IMessagesService messagesService,
        AccountContext accountContext,
        AppSettings appSettings) : base(navigationService)
    {
        var accountChanged = accountContext.WhenAnyValue(ctx => ctx.Account)
            .Select(account => account?.Id)
            .DistinctUntilChanged()
            .Skip(1)
            .Select(_ => Unit.Default);

        LoadBoxes = ReactiveCommand.CreateFromObservable((bool forceSync) => 
            messageBoxesService.GetMessageBoxesByAccountId(accountContext.Account, forceSync)
                .TakeUntil(accountChanged));

        _messageBoxes = LoadBoxes.ToProperty(this, vm => vm.MessageBoxes);

        var folderChanged = this.WhenAnyValue(vm => vm.CurrentBox, vm => vm.SelectedFolder)
            .Skip(1)
            .Select(_ => Unit.Default);

        LoadMessages = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            CurrentBox == null
                ? Observable.Return<IEnumerable<Message>>(Array.Empty<Message>())
                : messagesService.GetMessagesByBox(accountContext.Account, CurrentBox.GlobalKey, SelectedFolder,
                    forceSync)
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                    .TakeUntil(folderChanged.Merge(accountChanged)));

        _messages = LoadMessages.ToProperty(this, vm => vm.Messages);

        var searchedWords = this.WhenAnyValue(vm => vm.SearchText)
            .Skip(1)
            .Throttle(TimeSpan.FromMilliseconds(200), RxSchedulers.MainThreadScheduler)
            .Select(text => SearchableMessage.GetWords(text ?? string.Empty))
            .StartWith(Array.Empty<string>())
            .Publish()
            .RefCount(2);

        _displayedMessages = this.WhenAnyValue(vm => vm.Messages)
            .Select(messages => (Messages: messages, Searchable: messages?.Select(x => new SearchableMessage(x)).ToArray()))
            .CombineLatest(searchedWords, (list, words) => list.Messages == null || words.Length == 0
                ? Observable.Return(list.Messages)
                : Observable.Start<IEnumerable<Message>>(
                        () => list.Searchable.Where(x => x.ContainsAll(words)).Select(x => x.Message).ToArray(),
                        RxSchedulers.TaskpoolScheduler)
                    .ObserveOn(RxSchedulers.MainThreadScheduler))
            .Switch()
            .ToProperty(this, vm => vm.DisplayedMessages);

        _hasNoResults = searchedWords
            .CombineLatest(this.WhenAnyValue(vm => vm.Messages, vm => vm.DisplayedMessages),
                (words, lists) => words.Length > 0 && lists.Item1?.Any() == true && lists.Item2?.Any() == false)
            .ToProperty(this, vm => vm.HasNoResults);

        accountChanged
            .Subscribe(_ => SearchText = string.Empty)
            .DisposeWith(Disposables);

        ShowMessage = ReactiveCommand.CreateFromTask(async (AccountEntityId<Guid> messageId) =>
        {
            if (DisplayedMessages?.FirstOrDefault(x => x.Id == messageId) is not { } message)
            {
                return;
            }

            await navigationService.NavigateAsync(nameof(MessageView), (nameof(MessageViewModel.Message), message));

            if (!appSettings.DisableReadReceipts)
            {
                await messagesService.MarkMessageAsReadAsync(message.MessageBoxId, messageId);
            }
        });

        _canComposeMessages = this.WhenAnyValue(vm => vm.CurrentBox)
            .Select(box => box != null && messagesService.CanSendMessages(accountContext.Account))
            .ToProperty(this, vm => vm.CanComposeMessages, scheduler: RxSchedulers.MainThreadScheduler);

        ShowMessageComposer = ReactiveCommand.CreateFromTask(async _ =>
            await navigationService.NavigateAsync(nameof(ComposeMessageView), new NavigationParameters
            {
                { nameof(ComposeMessageViewModel.MessageBoxId), CurrentBox.GlobalKey },
                { KnownNavigationParameters.UseModalNavigation, true }
            }));

        this.WhenAnyValue(vm => vm.MessageBoxes)
            .WhereNotNull()
            .Subscribe(boxes => CurrentBox = boxes.SelectedOrFirst());

        var whenAnyFolder = this.WhenAnyValue(vm => vm.SelectedFolder);

        this.WhenAnyValue(vm => vm.CurrentBox)
            .CombineLatest(whenAnyFolder)
            .Select(_ => false) // don't force refresh
            // workaround empty CollectionView
            .Delay(TimeSpan.FromMilliseconds(100))
            .InvokeCommandWhenReady(LoadMessages)
            .DisposeWith(Disposables);

        MessageBus.Current.Listen<MessageReadEvent>()
            .Subscribe(e =>
            {
                if (Messages?.FirstOrDefault(x => x.MessageBoxId == e.MessageBoxId && x.Id.VulcanId == e.MessageId) is { } message)
                {
                    message.DateRead = e.DateRead;
                }
            })
            .DisposeWith(Disposables);

        MessageBus.Current.Listen<MessagesSyncedEvent>()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(e => e.MessageBoxId == CurrentBox?.GlobalKey && e.Folder == SelectedFolder)
            .Select(_ => false)
            .InvokeCommandWhenReady(LoadMessages)
            .DisposeWith(Disposables);

        accountContext
            .WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(_ => false) // don't force refresh
            .InvokeCommandWhenReady(LoadBoxes)
            .DisposeWith(Disposables);
    }
}