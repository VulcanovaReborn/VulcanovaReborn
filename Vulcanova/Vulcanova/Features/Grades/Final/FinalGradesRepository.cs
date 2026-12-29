using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Grades.Final;

public class FinalGradesRepository : IFinalGradesRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public FinalGradesRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<FinalGradesEntry>> GetFinalGradesForPupilAsync(int accountId, int pupilId, int periodId)
    {
        return (await _db.GetCollection<FinalGradesEntry>()
                .Query().Where(g => g.PupilId == pupilId && g.Id.AccountId == accountId && g.PeriodId == periodId).ToListAsync())
            .OrderBy(g => g.Subject.Name)
            .ToArray();
    }

    public async Task UpdatePupilFinalGradesAsync(IEnumerable<FinalGradesEntry> newGrades)
    {
        await _db.GetCollection<FinalGradesEntry>().UpsertAsync(newGrades);
    }

    public async Task ReplacePeriodGradesAsync(int accountId, int periodId, IEnumerable<FinalGradesEntry> grades)
    {
        await _db.ReplaceAsync(g => g.Id.AccountId == accountId && g.PeriodId == periodId, grades);
    }

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<FinalGradesEntry>().DeleteManyAsync(g => g.Id.AccountId == accountId);
    }
}