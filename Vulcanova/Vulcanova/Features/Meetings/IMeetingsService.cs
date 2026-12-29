using System;
using System.Collections.Generic;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Meetings;

public interface IMeetingsService
{
    bool AreMeetingsProvided(Account account);
    IObservable<IReadOnlyCollection<Meeting>> GetMeetings(Account account, bool forceSync = false);
}
