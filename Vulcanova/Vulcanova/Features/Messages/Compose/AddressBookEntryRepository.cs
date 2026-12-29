using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Messages.Compose;

public class AddressBookEntryRepository : IAddressBookEntryRepository
{
    private readonly LiteDatabaseAsync _db;

    public AddressBookEntryRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<AddressBookEntry>> GetBookEntriesForBoxAsync(Guid messageBoxId)
    {
        return await _db.GetCollection<AddressBookEntry>()
            .Query().Where(e => e.MessageBoxId == messageBoxId).ToListAsync();
    }

    public async Task ReplaceEntriesInBoxAsync(Guid messageBoxId, IEnumerable<AddressBookEntry> entries)
    {
        await _db.ReplaceAsync(e => e.MessageBoxId == messageBoxId, entries);
    }
}