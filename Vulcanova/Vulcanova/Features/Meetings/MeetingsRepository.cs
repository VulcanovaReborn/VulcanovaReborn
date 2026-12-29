using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Core.Data;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Meetings;

public class MeetingsRepository : IMeetingsRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public MeetingsRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<Meeting>> GetMeetingsAsync(int accountId)
        => await _db.GetCollection<Meeting>().Query()
            .Where(x => x.Id.AccountId == accountId)
            .ToListAsync();

    public Task UpdateMeetingsAsync(IEnumerable<Meeting> entries, int accountId)
        => _db.ReplaceAsync(x => x.Id.AccountId == accountId, entries);

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
        => await _db.GetCollection<Meeting>().DeleteManyAsync(x => x.Id.AccountId == accountId);
}
