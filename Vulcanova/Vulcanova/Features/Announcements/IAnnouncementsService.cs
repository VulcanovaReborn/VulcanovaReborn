using System;
using System.Collections.Generic;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Announcements;

public interface IAnnouncementsService
{
    bool AreAnnouncementsProvided(Account account);
    IObservable<IReadOnlyCollection<Announcement>> GetAnnouncements(Account account, bool forceSync = false);
}
