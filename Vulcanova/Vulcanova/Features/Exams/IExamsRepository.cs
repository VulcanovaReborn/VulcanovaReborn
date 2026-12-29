using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Exams;

public interface IExamsRepository
{
    Task<IEnumerable<Exam>> GetExamsForPupilAsync(int accountId, DateTime from, DateTime to);

    Task UpdateExamsForPupilAsync(int accountId, DateTime from, IEnumerable<Exam> entries);

    Task AddCustomExamAsync(Exam exam);

    Task DeleteCustomExamAsync(AccountEntityId id);
}