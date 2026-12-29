using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vulcanova.Core.Data;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Uonet.Api.MessageBox;

namespace Vulcanova.Features.Messages;

public interface IMessagesService
{
    IObservable<IEnumerable<Message>> GetMessagesByBox(
        Account account, Guid messageBoxId, MessageBoxFolder folder, bool forceSync = false);

    Task<Message> LoadContentAsync(Message message);

    bool CanSendMessages(Account account);

    bool CanReplyToMessages(Account account);

    bool CanMoveMessagesToTrash(Account account);

    bool LoadingContentMarksAsRead(Account account);

    void ReloadSentMessages(int accountId, Guid messageBoxId);

    Task MoveMessageToTrashAsync(Message message);

    Task MarkMessageAsReadAsync(Guid messageBoxId, AccountEntityId<Guid> messageId);
}