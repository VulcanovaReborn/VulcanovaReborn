using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Meetings;

public class MeetingsService : UonetResourceProvider, IMeetingsService
{
    private readonly IMeetingsRepository _repository;
    private readonly JournalClientProvider _journal;

    public MeetingsService(IMeetingsRepository repository, JournalClientProvider journal)
    {
        _repository = repository;
        _journal = journal;
    }

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);

    public bool AreMeetingsProvided(Account account)
        => account.UsesJournalClient && _journal.IsAvailable && _journal.Client.ProvidesMeetings(account);

    public IObservable<IReadOnlyCollection<Meeting>> GetMeetings(Account account, bool forceSync = false)
    {
        return Observable.Create<IReadOnlyCollection<Meeting>>(async observer =>
        {
            var resourceKey = $"Meetings_{account.Id}";

            observer.OnNext(await _repository.GetMeetingsAsync(account.Id));

            if (AreMeetingsProvided(account) && (ShouldSync(resourceKey) || forceSync))
            {
                await _repository.UpdateMeetingsAsync(await _journal.Client.GetMeetingsAsync(account), account.Id);

                SetJustSynced(resourceKey);

                observer.OnNext(await _repository.GetMeetingsAsync(account.Id));
            }

            observer.OnCompleted();
        });
    }
}
