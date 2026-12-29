using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Messages;

public class MessageBoxesRepository : IMessageBoxesRepository
{
    private readonly LiteDatabaseAsync _db;

    public MessageBoxesRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<MessageBox>> GetMessageBoxesForAccountAsync(int accountId)
    {
        return await _db.GetCollection<MessageBox>().Query().Where(b => b.Id.AccountId == accountId).ToListAsync();
    }

    public async Task<MessageBox> GetSelectedForAccountAsync(int accountId)
    {
        return await _db.GetCollection<MessageBox>()
            .FindOneAsync(b => b.Id.AccountId == accountId && b.IsSelected);
    }

    public async Task UpdateMessageBoxesForAccountAsync(int accountId, IEnumerable<MessageBox> boxes)
    {
        await _db.ReplaceAsync(e => e.Id.AccountId == accountId, boxes);
    }

    public async Task UpdateMessageBoxAsync(MessageBox box)
    {
        await _db.GetCollection<MessageBox>().UpdateAsync(box);
    }

    public async Task DeleteMessageBoxesForAccountAsync(int accountId)
    {
        await _db.GetCollection<MessageBox>().DeleteManyAsync(m => m.Id.AccountId == accountId);
    }
}