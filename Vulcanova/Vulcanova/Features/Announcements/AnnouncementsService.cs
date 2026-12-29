using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Announcements;

public class AnnouncementsService : UonetResourceProvider, IAnnouncementsService
{
    private readonly IAnnouncementsRepository _repository;
    private readonly JournalClientProvider _journal;

    public AnnouncementsService(IAnnouncementsRepository repository, JournalClientProvider journal)
    {
        _repository = repository;
        _journal = journal;
    }

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);

    public bool AreAnnouncementsProvided(Account account)
        => account.UsesJournalClient && _journal.IsAvailable && _journal.Client.ProvidesAnnouncements(account);

    public IObservable<IReadOnlyCollection<Announcement>> GetAnnouncements(Account account, bool forceSync = false)
    {
        return Observable.Create<IReadOnlyCollection<Announcement>>(async observer =>
        {
            var resourceKey = $"Announcements_{account.Id}";

            observer.OnNext(await _repository.GetAnnouncementsAsync(account.Id));

            if (AreAnnouncementsProvided(account) && (ShouldSync(resourceKey) || forceSync))
            {
                await _repository.UpdateAnnouncementsAsync(await _journal.Client.GetAnnouncementsAsync(account), account.Id);

                SetJustSynced(resourceKey);

                observer.OnNext(await _repository.GetAnnouncementsAsync(account.Id));
            }

            observer.OnCompleted();
        });
    }
}
