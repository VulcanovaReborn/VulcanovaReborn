using System;
using System.Reactive.Linq;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.School;

public class SchoolInfoService : UonetResourceProvider, ISchoolInfoService
{
    private readonly ISchoolInfoRepository _repository;
    private readonly JournalClientProvider _journal;

    public SchoolInfoService(ISchoolInfoRepository repository, JournalClientProvider journal)
    {
        _repository = repository;
        _journal = journal;
    }

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromDays(7);

    public IObservable<SchoolInfo> GetSchoolInfo(Account account, bool forceSync = false)
    {
        return Observable.Create<SchoolInfo>(async observer =>
        {
            var resourceKey = $"SchoolInfo_{account.Id}";

            observer.OnNext(await _repository.GetSchoolInfoAsync(account.Id) ?? CreateFromAccount(account));

            if (account.UsesJournalClient && _journal.IsAvailable && (ShouldSync(resourceKey) || forceSync))
            {
                var schoolInfo = await _journal.Client.GetSchoolInfoAsync(account);

                await _repository.UpdateSchoolInfoAsync(schoolInfo);

                SetJustSynced(resourceKey);

                observer.OnNext(schoolInfo);
            }

            observer.OnCompleted();
        });
    }

    private static SchoolInfo CreateFromAccount(Account account) => new()
    {
        AccountId = account.Id,
        Name = account.ConstituentUnit?.Name ?? account.Unit?.DisplayName,
        Address = account.ConstituentUnit?.Address ?? account.Unit?.Address
    };
}
