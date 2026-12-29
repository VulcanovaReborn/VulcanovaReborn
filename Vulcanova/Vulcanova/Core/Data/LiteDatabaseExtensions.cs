using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using LiteDB.Async;

namespace Vulcanova.Core.Data;

public static class LiteDatabaseExtensions
{
    private static readonly SemaphoreSlim ReplaceSemaphore = new(1, 1);

    public static async Task MoveToAccountAsync<T, TId>(this ILiteCollectionAsync<T> collection,
        Func<T, AccountEntityId<TId>> getId, int fromAccountId, int toAccountId)
    {
        var entities = (await collection.FindAllAsync()).Where(x => getId(x).AccountId == fromAccountId).ToArray();

        foreach (var entity in entities)
        {
            getId(entity).AccountId = toAccountId;
        }

        await collection.UpsertAsync(entities);
        await collection.DeleteManyAsync($"$._id.{nameof(AccountEntityId<TId>.AccountId)} = @0", fromAccountId);
    }

    public static async Task ReplaceAsync<T>(this LiteDatabaseAsync db, Expression<Func<T, bool>> replaced,
        IEnumerable<T> entities)
    {
        await ReplaceSemaphore.WaitAsync();

        try
        {
            using var transaction = await db.BeginTransactionAsync();
            var collection = transaction.GetCollection<T>();

            await collection.DeleteManyAsync(replaced);
            await collection.UpsertAsync(entities);
            await transaction.CommitAsync();
        }
        finally
        {
            ReplaceSemaphore.Release();
        }
    }
}
