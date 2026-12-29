using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Uonet.Api.MessageBox;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Messages;

public class MessagesRepository : IMessagesRepository
{
    private readonly LiteDatabaseAsync _db;

    public MessagesRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Message>> GetMessagesByBoxAsync(Guid messageBoxId, MessageBoxFolder folder)
    {
        return (await _db.GetCollection<Message>()
            .Query().Where(m => m.MessageBoxId == messageBoxId && m.Folder == folder).ToListAsync())
            .OrderByDescending(x => x.DateSent)
            .ToArray();
    }

    public async Task UpsertMessagesForBoxAsync(Guid messageBoxId, IEnumerable<Message> messages)
    {
        await _db.GetCollection<Message>()
            .UpsertAsync(messages);
    }

    public async Task ReplaceMessagesInFolderAsync(Guid messageBoxId, MessageBoxFolder folder,
        IEnumerable<Message> messages)
    {
        var newMessages = messages.ToArray();
        var loadedMessages = (await GetMessagesByBoxAsync(messageBoxId, folder))
            .Where(x => x.JournalData != null && !string.IsNullOrEmpty(x.Content))
            .ToDictionary(x => x.Id.VulcanId);

        foreach (var message in newMessages.Where(x => x.NeedsContentRefresh))
        {
            if (!loadedMessages.TryGetValue(message.Id.VulcanId, out var loaded)) continue;

            message.Content = loaded.Content;
            message.Attachments = loaded.Attachments;
            message.NeedsContentRefresh = loaded.NeedsContentRefresh;
        }

        await _db.ReplaceAsync(m => m.MessageBoxId == messageBoxId && m.Folder == folder, newMessages);
    }

    public async Task<Message> GetMessageAsync(Guid messageBoxId, Guid messageId)
    {
        return await _db.GetCollection<Message>()
            .FindOneAsync(m => m.MessageBoxId == messageBoxId && m.Id.VulcanId == messageId);
    }

    public async Task UpdateMessageAsync(Message message)
    {
        await _db.GetCollection<Message>().UpdateAsync(message);
    }

    public async Task DeleteMessagesInBoxAsync(Guid messageBoxId)
    {
        await _db.GetCollection<Message>().DeleteManyAsync(m => m.MessageBoxId == messageBoxId);
    }
}