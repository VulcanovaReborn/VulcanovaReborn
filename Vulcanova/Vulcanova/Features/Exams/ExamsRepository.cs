using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Exams;

public class ExamsRepository : IExamsRepository, IHasAccountRemovalCleanup, IHasUserContent
{
    private const string CustomExamsCollection = "CustomExam";

    private readonly LiteDatabaseAsync _db;

    public ExamsRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Exam>> GetExamsForPupilAsync(int accountId, DateTime from, DateTime to)
    {
        Expression<Func<Exam, bool>> isInRange = e => e.Id.AccountId == accountId
                                                      && e.Deadline >= from
                                                      && e.Deadline <= to;

        var exams = await _db.GetCollection<Exam>().Query().Where(isInRange).ToListAsync();
        var customExams = await _db.GetCollection<Exam>(CustomExamsCollection).Query().Where(isInRange).ToListAsync();

        return exams.Concat(customExams).ToArray();
    }

    public async Task UpdateExamsForPupilAsync(int accountId, DateTime from, IEnumerable<Exam> entries)
    {
        await _db.ReplaceAsync(e => e.Id.AccountId == accountId && e.Deadline >= from, entries);
    }

    public async Task AddCustomExamAsync(Exam exam)
    {
        await _db.GetCollection<Exam>(CustomExamsCollection).InsertAsync(exam);
    }

    public async Task DeleteCustomExamAsync(AccountEntityId id)
    {
        await _db.GetCollection<Exam>(CustomExamsCollection)
            .DeleteManyAsync(e => e.Id.AccountId == id.AccountId && e.Id.VulcanId == id.VulcanId);
    }

    Task IHasUserContent.MoveUserContentAsync(int fromAccountId, int toAccountId) =>
        _db.GetCollection<Exam>(CustomExamsCollection).MoveToAccountAsync(x => x.Id, fromAccountId, toAccountId);

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<Exam>().DeleteManyAsync(e => e.Id.AccountId == accountId);
        await _db.GetCollection<Exam>(CustomExamsCollection).DeleteManyAsync(e => e.Id.AccountId == accountId);
    }
}