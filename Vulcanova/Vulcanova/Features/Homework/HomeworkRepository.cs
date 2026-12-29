using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Core.Data;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Homework;

public class HomeworkRepository : IHomeworkRepository, IHasAccountRemovalCleanup, IHasUserContent
{
    private const string CustomHomeworkCollection = "CustomHomework";

    private readonly LiteDatabaseAsync _db;
        
    public HomeworkRepository(LiteDatabaseAsync db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Homework>> GetHomeworkForPupilAsync(int accountId, int pupilId)
    {
        var homework = await _db.GetCollection<Homework>()
            .Query().Where(h => h.PupilId == pupilId && h.Id.AccountId == accountId).ToListAsync();
        var customHomework = await _db.GetCollection<Homework>(CustomHomeworkCollection)
            .Query().Where(h => h.Id.AccountId == accountId).ToListAsync();

        var completedKeys = (await _db.GetCollection<HomeworkCompletion>()
            .Query().Where(c => c.Id.AccountId == accountId).ToListAsync())
            .Select(c => c.Id.VulcanId)
            .ToHashSet();

        var entries = homework.Concat(customHomework).ToArray();

        foreach (var entry in entries)
        {
            entry.IsCompleted = completedKeys.Contains(entry.GetCompletionKey());
        }

        return entries;
    }

    public async Task UpdateHomeworkEntriesAsync(IEnumerable<Homework> entries, int accountId, DateTime from)
    {
        await _db.ReplaceAsync(h => h.Id.AccountId == accountId && h.Deadline >= from, entries);
    }

    public async Task AddCustomHomeworkAsync(Homework homework)
    {
        await _db.GetCollection<Homework>(CustomHomeworkCollection).InsertAsync(homework);
    }

    public async Task SetCompletedAsync(Homework homework, bool isCompleted)
    {
        var completions = _db.GetCollection<HomeworkCompletion>();
        var accountId = homework.Id.AccountId;
        var key = homework.GetCompletionKey();

        if (isCompleted)
        {
            await completions.UpsertAsync(new HomeworkCompletion
            {
                Id = new AccountEntityId<string> { AccountId = accountId, VulcanId = key }
            });
        }
        else
        {
            await completions.DeleteManyAsync(c => c.Id.AccountId == accountId && c.Id.VulcanId == key);
        }
    }

    public async Task DeleteCustomHomeworkAsync(AccountEntityId id)
    {
        await _db.GetCollection<Homework>(CustomHomeworkCollection)
            .DeleteManyAsync(h => h.Id.AccountId == id.AccountId && h.Id.VulcanId == id.VulcanId);
    }

    async Task IHasUserContent.MoveUserContentAsync(int fromAccountId, int toAccountId)
    {
        await _db.GetCollection<Homework>(CustomHomeworkCollection).MoveToAccountAsync(x => x.Id, fromAccountId, toAccountId);
        await _db.GetCollection<HomeworkCompletion>().MoveToAccountAsync(x => x.Id, fromAccountId, toAccountId);
    }

    async Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        await _db.GetCollection<Homework>().DeleteManyAsync(h => h.Id.AccountId == accountId);
        await _db.GetCollection<Homework>(CustomHomeworkCollection).DeleteManyAsync(h => h.Id.AccountId == accountId);
        await _db.GetCollection<HomeworkCompletion>().DeleteManyAsync(c => c.Id.AccountId == accountId);
    }
}