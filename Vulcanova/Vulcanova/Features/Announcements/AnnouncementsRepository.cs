using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Core.Data;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Announcements;

public class AnnouncementsRepository : IAnnouncementsRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public AnnouncementsRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<Announcement>> GetAnnouncementsAsync(int accountId)
        => await _db.GetCollection<Announcement>().Query()
            .Where(x => x.Id.AccountId == accountId)
            .ToListAsync();

    public Task UpdateAnnouncementsAsync(IEnumerable<Announcement> entries, int accountId)
        => _db.ReplaceAsync(x => x.Id.AccountId == accountId, entries);

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
        => await _db.GetCollection<Announcement>().DeleteManyAsync(x => x.Id.AccountId == accountId);
}
