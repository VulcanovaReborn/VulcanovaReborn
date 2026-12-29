using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Attendance;

public class LessonsRepository : ILessonsRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public LessonsRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Lesson>> GetLessonsForAccountAsync(int accountId, DateTime monthAndYear)
    {
        return await _db.GetCollection<Lesson>()
            .Query().Where(g =>
                g.Id.AccountId == accountId && g.Date.Year == monthAndYear.Year && g.Date.Month == monthAndYear.Month).ToListAsync();
    }

    public async Task<IEnumerable<Lesson>> GetLessonsBetweenAsync(int accountId, DateTime start, DateTime end)
    {
        return await _db.GetCollection<Lesson>()
            .Query().Where(g => g.Id.AccountId == accountId && g.Date >= start && g.Date <= end).ToListAsync();
    }

    public async Task ReplaceLessonsForAccountAsync(IEnumerable<Lesson> entries, int accountId, DateTime from,
        DateTime to)
    {
        await _db.ReplaceAsync(g => g.Id.AccountId == accountId && g.Date >= from && g.Date <= to, entries);
    }

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<Lesson>().DeleteManyAsync(l => l.Id.AccountId == accountId);
    }
}