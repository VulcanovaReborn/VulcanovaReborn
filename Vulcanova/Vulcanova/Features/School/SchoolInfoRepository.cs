using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.School;

public class SchoolInfoRepository : ISchoolInfoRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public SchoolInfoRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public Task<SchoolInfo> GetSchoolInfoAsync(int accountId)
        => _db.GetCollection<SchoolInfo>().FindByIdAsync(accountId);

    public Task UpdateSchoolInfoAsync(SchoolInfo schoolInfo)
        => _db.GetCollection<SchoolInfo>().UpsertAsync(schoolInfo);

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
        => await _db.GetCollection<SchoolInfo>().DeleteAsync(accountId);
}
