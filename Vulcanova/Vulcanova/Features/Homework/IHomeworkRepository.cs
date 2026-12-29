using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Homework;

public interface IHomeworkRepository
{
    Task<IEnumerable<Homework>> GetHomeworkForPupilAsync(int accountId, int pupilId);
    Task UpdateHomeworkEntriesAsync(IEnumerable<Homework> entries, int accountId, DateTime from);
    Task AddCustomHomeworkAsync(Homework homework);
    Task SetCompletedAsync(Homework homework, bool isCompleted);
    Task DeleteCustomHomeworkAsync(AccountEntityId id);
}