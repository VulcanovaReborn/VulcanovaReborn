using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vulcanova.Features.Announcements;

public interface IAnnouncementsRepository
{
    Task<IReadOnlyCollection<Announcement>> GetAnnouncementsAsync(int accountId);
    Task UpdateAnnouncementsAsync(IEnumerable<Announcement> entries, int accountId);
}
