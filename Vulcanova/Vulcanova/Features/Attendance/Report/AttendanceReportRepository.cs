using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB.Async;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Attendance.Report;

public class AttendanceReportRepository : IAttendanceReportRepository, IHasAccountRemovalCleanup
{
    private readonly LiteDatabaseAsync _liteDatabaseAsync;

    public AttendanceReportRepository(LiteDatabaseAsync liteDatabaseAsync)
    {
        _liteDatabaseAsync = liteDatabaseAsync;
    }

    public async Task<IEnumerable<AttendanceReport>> GetAttendanceReportsAsync(int accountId)
    {
        return await _liteDatabaseAsync.GetCollection<AttendanceReport>()
            .Query().Where(r => r.AccountId == accountId).ToListAsync();
    }

    public async Task UpdateAttendanceReportsAsync(int accountId, ICollection<AttendanceReport> reports)
    {
        await _liteDatabaseAsync.GetCollection<AttendanceReport>()
            .UpsertAsync(reports);

        await _liteDatabaseAsync.GetCollection<AttendanceReport>()
            .DeleteManyAsync(x => x.AccountId == accountId && !reports.Select(r => r.Id).Contains(x.Id));
    }

    public async Task DoPostRemovalCleanUpAsync(int accountId)
    {
        await _liteDatabaseAsync.GetCollection<AttendanceReport>().DeleteManyAsync(x => x.AccountId == accountId);
    }
}