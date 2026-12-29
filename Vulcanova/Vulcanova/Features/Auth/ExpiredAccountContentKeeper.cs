using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB;
using LiteDB.Async;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Auth;

public sealed class ExpiredAccountContentKeeper
{
    private readonly LiteDatabaseAsync _db;
    private readonly IEnumerable<IHasUserContent> _contentOwners;

    public ExpiredAccountContentKeeper(LiteDatabaseAsync db, IEnumerable<IHasUserContent> contentOwners)
    {
        _db = db;
        _contentOwners = contentOwners;
    }

    public async Task SetAsideAsync(Account account)
    {
        var expiredAccount = new ExpiredAccount { Id = -account.Id, Owner = GetOwner(account) };

        await MoveAsync(account.Id, expiredAccount.Id);
        await _db.GetCollection<ExpiredAccount>().UpsertAsync(expiredAccount);
    }

    public async Task RestoreAsync(Account account)
    {
        var owner = GetOwner(account);
        var expiredAccounts = _db.GetCollection<ExpiredAccount>();
        var expiredAccount = (await expiredAccounts.FindAllAsync()).FirstOrDefault(x => x.Owner == owner || x.Owner == GetOwnerWithoutRole(account));

        if (expiredAccount == null)
        {
            return;
        }

        await MoveAsync(expiredAccount.Id, account.Id);
        await expiredAccounts.DeleteAsync(expiredAccount.Id);
    }

    private async Task MoveAsync(int fromAccountId, int toAccountId)
    {
        foreach (var contentOwner in _contentOwners)
        {
            await contentOwner.MoveUserContentAsync(fromAccountId, toAccountId);
        }
    }

    private static string GetOwner(Account account) =>
        string.Join('|', GetOwnerWithoutRole(account), account.Pupil.Id, account.CaretakerId, account.Login?.LoginRole);

    private static string GetOwnerWithoutRole(Account account) =>
        string.Join('|', account.Pupil.FirstName, account.Pupil.Surname, account.Unit?.Short);

    public sealed class ExpiredAccount
    {
        [BsonId]
        public int Id { get; set; }
        public string Owner { get; set; }
    }
}
