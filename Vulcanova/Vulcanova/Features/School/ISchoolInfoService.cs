using System;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.School;

public interface ISchoolInfoService
{
    IObservable<SchoolInfo> GetSchoolInfo(Account account, bool forceSync = false);
}
