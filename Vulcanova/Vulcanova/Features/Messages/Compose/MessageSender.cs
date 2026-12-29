using Vulcanova.Features.Auth.Accounts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth;
using Vulcanova.Uonet.Api.Common.Models;
using Vulcanova.Uonet.Api.MessageBox;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Messages.Compose;

public class MessageSender : IMessageSender
{
    private readonly IApiClientFactory _apiClientFactory;
    private readonly IAccountRepository _accountRepository;
    private readonly JournalClientProvider _journal;
    private readonly IMessagesService _messagesService;

    public MessageSender(IAccountRepository accountRepository, IApiClientFactory apiClientFactory, JournalClientProvider journal,
        IMessagesService messagesService)
    {
        _accountRepository = accountRepository;
        _apiClientFactory = apiClientFactory;
        _journal = journal;
        _messagesService = messagesService;
    }

    public async Task SendMessageAsync(int accountId, AddressBookEntry recipient, string subject, string message,
        Message inReplyTo)
    {
        var account = await _accountRepository.GetByIdAsync(accountId);

        if (account.UsesJournalClient)
        {
            await _journal.Client.SendMessageAsync(account, recipient, subject, message, inReplyTo);
        }
        else
        {
            await SendThroughApiAsync(account, recipient, subject, message, inReplyTo);
        }

        _messagesService.ReloadSentMessages(accountId, recipient.MessageBoxId);
    }

    private async Task SendThroughApiAsync(Account account, AddressBookEntry recipient, string subject, string message,
        Message inReplyTo)
    {
        var apiClient = await _apiClientFactory.GetAuthenticatedAsync(account);

        var isNewThread = inReplyTo == null;
        var threadKey = inReplyTo?.ThreadKey ?? Guid.NewGuid();

        var request = new SendMessageRequest
        {
            Id = Guid.NewGuid(),
            GlobalKey = isNewThread ? threadKey : Guid.NewGuid(),
            Partition = account.Partition,
            ThreadKey = threadKey,
            Subject = subject,
            Content = PrepareMessageForSending(message),
            Status = 1,
            Owner = recipient.MessageBoxId,
            DateSent = DateTimeInfo.FromDateTime(DateTime.Now),
            DateRead = null,
            Sender = new SendMessageRequestCorrespondent
            {
                Id = "0",
                Partition = account.Partition,
                Owner = recipient.MessageBoxId,
                GlobalKey = recipient.MessageBoxId,
                HasRead = 0
            },
            Receiver = new List<SendMessageRequestCorrespondent>
            {
                new SendMessageRequestCorrespondent
                {
                    Id = $"{recipient.MessageBoxId}-{recipient.Id}",
                    Partition = account.Partition,
                    Owner = recipient.MessageBoxId,
                    GlobalKey = recipient.Id,
                    HasRead = 0
                }
            },
            Attachments = new List<Attachment>()
        };

        await apiClient.PostAsync(SendMessageRequest.ApiEndpoint, request);
    }

    private static string PrepareMessageForSending(string message) =>
        string.Join(string.Empty, message.Split(Environment.NewLine)
            .Select(line => line != string.Empty ? $"<p>{line}</p>" : "<br>"));
}