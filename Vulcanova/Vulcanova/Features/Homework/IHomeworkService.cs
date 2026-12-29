using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vulcanova.Features.Homework;

public interface IHomeworkService
{
    IObservable<IEnumerable<Homework>> GetHomework(int accountId,  int periodId, bool forceSync = false);
    Task SetCompletedAsync(Homework homework, bool isCompleted);
}