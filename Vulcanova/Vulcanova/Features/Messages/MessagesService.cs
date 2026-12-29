using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using AutoMapper;
using ReactiveUI;
using Vulcanova.Core.Data;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Uonet.Api.MessageBox;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Messages;

public class MessagesService : UonetResourceProvider, IMessagesService
{
    private static readonly ConcurrentDictionary<string, Lazy<Task>> RunningSyncs = new();

    private readonly IApiClientFactory _apiClientFactory;
    private readonly IAccountRepository _accountRepository;
    private readonly IMessagesRepository _messagesRepository;
    private readonly IMapper _mapper;
    private readonly JournalClientProvider _journal;

    public MessagesService(
        IApiClientFactory apiClientFactory,
        IAccountRepository accountRepository,
        IMapper mapper,
        IMessagesRepository messagesRepository,
        JournalClientProvider journal)
    {
        _apiClientFactory = apiClientFactory;
        _accountRepository = accountRepository;
        _mapper = mapper;
        _messagesRepository = messagesRepository;
        _journal = journal;
    }

    public IObservable<IEnumerable<Message>> GetMessagesByBox(
        Account account, Guid messageBoxId, MessageBoxFolder folder, bool forceSync = false)
    {
        return Observable.Create<IEnumerable<Message>>(async observer =>
        {
            var resourceKey = GetResourceKey(account.Id, messageBoxId, folder);

            var items = await _messagesRepository.GetMessagesByBoxAsync(messageBoxId, folder);

            observer.OnNext(items);

            if (ShouldSync(resourceKey) || forceSync)
            {
                await RunningSyncs.GetOrAdd(resourceKey, _ => new Lazy<Task>(
                    () => SyncMessagesAsync(account, messageBoxId, folder, resourceKey))).Value;

                items = await _messagesRepository.GetMessagesByBoxAsync(messageBoxId, folder);

                observer.OnNext(items);
            }

            observer.OnCompleted();
        });
    }

    public async Task<Message> LoadContentAsync(Message message)
    {
        var account = await _accountRepository.GetByIdAsync(message.Id.AccountId);

        await _journal.Client.LoadMessageContentAsync(account, message);

        var stored = await _messagesRepository.GetMessageAsync(message.MessageBoxId, message.Id.VulcanId) ?? message;
        stored.Content = message.Content;
        stored.Attachments = message.Attachments;
        stored.NeedsContentRefresh = message.NeedsContentRefresh;

        var markedAsRead = stored.Folder == MessageBoxFolder.Received
                           && stored.DateRead == null
                           && LoadingContentMarksAsRead(account);

        if (markedAsRead)
        {
            stored.DateRead = DateTime.UtcNow;
        }

        await _messagesRepository.UpdateMessageAsync(stored);

        if (markedAsRead)
        {
            MessageBus.Current.SendMessage(
                new MessageReadEvent(stored.MessageBoxId, stored.Id.VulcanId, stored.DateRead.Value));
        }

        return stored;
    }

    public bool CanSendMessages(Account account) =>
        !account.UsesJournalClient || _journal.Client.CanSendMessages(account);

    public bool CanReplyToMessages(Account account) =>
        !account.UsesJournalClient || _journal.Client.CanReplyToMessages(account);

    public bool CanMoveMessagesToTrash(Account account) =>
        !account.UsesJournalClient || _journal.Client.CanMoveMessagesToTrash(account);

    public bool LoadingContentMarksAsRead(Account account) =>
        account.UsesJournalClient && _journal.Client.LoadingContentMarksAsRead(account);

    public async Task MarkMessageAsReadAsync(Guid messageBoxId, AccountEntityId<Guid> messageId)
    {
        var account = await _accountRepository.GetByIdAsync(messageId.AccountId);

        var message = await _messagesRepository.GetMessageAsync(messageBoxId, messageId.VulcanId);

        if (account.UsesJournalClient)
        {
            if (message.Folder != MessageBoxFolder.Received || message.DateRead != null)
            {
                return;
            }

            await _journal.Client.MarkMessageAsReadAsync(account, message);

            message = await _messagesRepository.GetMessageAsync(messageBoxId, messageId.VulcanId) ?? message;
        }
        else
        {
            var apiClient = await _apiClientFactory.GetAuthenticatedAsync(account);

            await apiClient.PostAsync(ChangeMessageStatusRequest.ApiEndpoint,
                new ChangeMessageStatusRequest(messageBoxId, messageId.VulcanId, ChangeMessageStatusRequest.SetMessageStatus.Read));
        }
        message.DateRead = DateTime.UtcNow;

        await _messagesRepository.UpdateMessageAsync(message);

        MessageBus.Current.SendMessage(new MessageReadEvent(messageBoxId, messageId.VulcanId, message.DateRead.Value));
    }

    public async Task MoveMessageToTrashAsync(Message message)
    {
        var account = await _accountRepository.GetByIdAsync(message.Id.AccountId);

        if (account.UsesJournalClient)
        {
            await _journal.Client.MoveMessageToTrashAsync(account, message);
        }
        else
        {
            var apiClient = await _apiClientFactory.GetAuthenticatedAsync(account);

            await apiClient.PostAsync(ChangeMessageStatusRequest.ApiEndpoint,
                new ChangeMessageStatusRequest(message.MessageBoxId, message.Id.VulcanId,
                    ChangeMessageStatusRequest.SetMessageStatus.Trash));
        }

        var previousFolder = message.Folder;
        var stored = await _messagesRepository.GetMessageAsync(message.MessageBoxId, message.Id.VulcanId) ?? message;
        stored.Folder = MessageBoxFolder.Deleted;

        await _messagesRepository.UpdateMessageAsync(stored);
        ForgetLastSync(GetResourceKey(account.Id, message.MessageBoxId, MessageBoxFolder.Deleted));

        MessageBus.Current.SendMessage(new MessagesSyncedEvent(message.MessageBoxId, previousFolder));
    }

    public void ReloadSentMessages(int accountId, Guid messageBoxId)
    {
        ForgetLastSync(GetResourceKey(accountId, messageBoxId, MessageBoxFolder.Sent));
        MessageBus.Current.SendMessage(new MessagesSyncedEvent(messageBoxId, MessageBoxFolder.Sent));
    }

    private async Task SyncMessagesAsync(
        Account account, Guid messageBoxId, MessageBoxFolder folder, string resourceKey)
    {
        try
        {
            if (account.UsesJournalClient)
            {
                var journalMessages = await _journal.Client.GetMessagesAsync(account, messageBoxId, folder);

                await _messagesRepository.ReplaceMessagesInFolderAsync(messageBoxId, folder, journalMessages);
            }
            else
            {
                var onlineEntries = await FetchMessagesByBoxAsync(account, messageBoxId, folder);

                await _messagesRepository.UpsertMessagesForBoxAsync(messageBoxId, onlineEntries);
            }

            SetJustSynced(resourceKey);
        }
        finally
        {
            RunningSyncs.TryRemove(resourceKey, out _);
        }

        MessageBus.Current.SendMessage(new MessagesSyncedEvent(messageBoxId, folder));
    }

    private async Task<Message[]> FetchMessagesByBoxAsync(Account account, Guid messageBoxId, MessageBoxFolder folder)
    {
        var lastSync = GetLastSync(GetResourceKey(account.Id, messageBoxId, folder));

        var query = new GetMessagesByMessageBoxQuery(messageBoxId, folder, lastSync,
            PageSize: int.MaxValue);

        var apiClient = await _apiClientFactory.GetAuthenticatedAsync(account);

        var response = await apiClient.GetAsync(GetMessagesByMessageBoxQuery.ApiEndpoint, query);

        var messages = response.Envelope
            .Select(_mapper.Map<Message>)
            .ToArray();

        foreach (var message in messages)
        {
            message.Id.AccountId = account.Id;
            message.MessageBoxId = messageBoxId;
            message.Folder = folder;
        }

        return messages;
    }
    
    private static string GetResourceKey(int accountId, Guid messageBoxId, MessageBoxFolder folder)
        => $"Messages_{accountId}_{messageBoxId}_{folder}";

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);
}

public record MessageReadEvent(Guid MessageBoxId, Guid MessageId, DateTime DateRead);

public record MessagesSyncedEvent(Guid MessageBoxId, MessageBoxFolder Folder);