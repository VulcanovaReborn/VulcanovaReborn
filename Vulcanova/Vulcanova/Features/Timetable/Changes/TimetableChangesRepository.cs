using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Timetable.Changes;

public class TimetableChangesRepository : ITimetableChangesRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _db;

    public TimetableChangesRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<TimetableChangeEntry>> GetEntriesForPupilAsync(int accountId, int pupilId,
        DateTime monthAndYear)
    {
        return await _db.GetCollection<TimetableChangeEntry>()
            .Query().Where(g =>
                g.PupilId == pupilId && g.Id.AccountId == accountId && g.LessonDate.Year == monthAndYear.Year &&
                (g.LessonDate.Month == monthAndYear.Month || (g.ChangeDate != null && g.ChangeDate.Value.Month == monthAndYear.Month))).ToListAsync();
    }

    public async Task UpsertEntriesAsync(int accountId, IEnumerable<TimetableChangeEntry> entries, DateTime monthAndYear)
    {
        await _db.ReplaceAsync(g => g.Id.AccountId == accountId && g.LessonDate.Year == monthAndYear.Year &&
                                    g.LessonDate.Month == monthAndYear.Month, entries);
    }

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<TimetableChangeEntry>().DeleteManyAsync(n => n.Id.AccountId == accountId);
    }
}