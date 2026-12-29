using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vulcanova.Features.Meetings;

public interface IMeetingsRepository
{
    Task<IReadOnlyCollection<Meeting>> GetMeetingsAsync(int accountId);
    Task UpdateMeetingsAsync(IEnumerable<Meeting> entries, int accountId);
}
