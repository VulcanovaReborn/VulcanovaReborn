using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Grades;

public class AverageGradesRepository : IAverageGradesRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public AverageGradesRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<AverageGrade>> GetAverageGradesForPupilAsync(int accountId, int pupilId, int periodId)
    {
        return await _db.GetCollection<AverageGrade>()
            .Query().Where(g => g.PupilId == pupilId && g.Id.AccountId == accountId && g.PeriodId == periodId).ToListAsync();
    }

    public async Task UpdatePupilAverageGradesAsync(IEnumerable<AverageGrade> newGrades)
    {
        await _db.GetCollection<AverageGrade>().UpsertAsync(newGrades);
    }

    public async Task ReplacePeriodGradesAsync(int accountId, int periodId, IEnumerable<AverageGrade> grades)
    {
        await _db.ReplaceAsync(g => g.Id.AccountId == accountId && g.PeriodId == periodId, grades);
    }

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<AverageGrade>().DeleteManyAsync(g => g.Id.AccountId == accountId);
    }
}