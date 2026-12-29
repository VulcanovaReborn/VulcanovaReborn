using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Vulcanova.Core.Uonet;
using Vulcanova.Extensions;
using Vulcanova.Features.Attendance.Report;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api;
using Vulcanova.Uonet.Api.Lessons;
using Vulcanova.Uonet.Api.Presence;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Attendance;

public class LessonsService : UonetResourceProvider, ILessonsService
{
    private static readonly TimeSpan SchoolYearDataLifespan = TimeSpan.FromDays(1);

    private readonly ILessonsRepository _changesRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IApiClientFactory _apiClientFactory;
    private readonly IMapper _mapper;
    private readonly IAttendanceReportService _attendanceReportService;
    private readonly JournalClientProvider _journal;

    public LessonsService(ILessonsRepository changesRepository,
        IAccountRepository accountRepository,
        IApiClientFactory apiClientFactory,
        IMapper mapper,
        IAttendanceReportService attendanceReportService,
        JournalClientProvider journal)
    {
        _changesRepository = changesRepository;
        _accountRepository = accountRepository;
        _apiClientFactory = apiClientFactory;
        _mapper = mapper;
        _attendanceReportService = attendanceReportService;
        _journal = journal;
    }

    public IObservable<IEnumerable<Lesson>> GetLessonsByMonth(int accountId, DateTime monthAndYear, bool forceSync = false)
    {
        return Observable.Create<IEnumerable<Lesson>>(async observer =>
        {
            var account = await _accountRepository.GetByIdAsync(accountId);

            var resourceKey = GetTimetableResourceKey(account, monthAndYear);

            var items = await _changesRepository.GetLessonsForAccountAsync(account.Id, monthAndYear);

            observer.OnNext(items);

            if (ShouldSync(resourceKey) || forceSync)
            {
                var (from, to) = (monthAndYear.AlignToStartOfMonth(), monthAndYear.AlignToEndOfMonth());
                var schoolYear = account.GetSchoolYearDuration();
                var schoolYearResourceKey = $"Lessons_{account.Id}_SchoolYear_{schoolYear.Start:yyyy-MM-dd}";

                var syncsSchoolYear = from <= schoolYear.End && to >= schoolYear.Start
                    && DateTime.UtcNow - GetLastSync(schoolYearResourceKey) > SchoolYearDataLifespan;

                if (syncsSchoolYear && !items.Any())
                {
                    var monthEntries = await FetchEntriesForMonthAndYear(account, from, to);

                    await _changesRepository.ReplaceLessonsForAccountAsync(monthEntries, account.Id, from, to);

                    observer.OnNext(await _changesRepository.GetLessonsForAccountAsync(account.Id, monthAndYear));
                }

                if (syncsSchoolYear)
                {
                    from = from < schoolYear.Start ? from : schoolYear.Start;
                    to = to > schoolYear.End ? to : schoolYear.End;
                }

                var onlineEntries = await FetchEntriesForMonthAndYear(account, from, to);

                await _changesRepository.ReplaceLessonsForAccountAsync(onlineEntries, account.Id, from, to);

                if (syncsSchoolYear)
                {
                    SetJustSynced(schoolYearResourceKey);
                }

                SetJustSynced(resourceKey);

                items = await _changesRepository.GetLessonsForAccountAsync(account.Id, monthAndYear);

                observer.OnNext(items);

                await _attendanceReportService.InvalidateReportsAsync(account.Id);
            }

            observer.OnCompleted();
        });
    }

    private async Task<Lesson[]> FetchEntriesForMonthAndYear(Account account, DateTime from, DateTime to)
    {
        if (account.UsesJournalClient)
        {
            return await _journal.Client.GetLessonsAsync(account, from, to);
        }

        var query = new GetLessonsByPupilQuery(account.Pupil.Id, from, to, DateTime.MinValue);

        var client = await _apiClientFactory.GetAuthenticatedAsync(account);

        var response = client.GetAllAsync(GetLessonsByPupilQuery.ApiEndpoint, query);

        var lessons = await response.Select(_mapper.Map<Lesson>).ToArrayAsync();

        foreach (var lesson in lessons)
        {
            lesson.Id.AccountId = account.Id;
        }

        return lessons;
    }

    public bool ExcusesWholeDays(Account account) =>
        account.UsesJournalClient && _journal.Client.ExcusesWholeDays(account);

    public async Task SubmitAbsenceJustificationAsync(int accountId, IReadOnlyCollection<Lesson> lessons, string message)
    {
        var account = await _accountRepository.GetByIdAsync(accountId);
        if (account.UsesJournalClient)
        {
            await _journal.Client.JustifyAbsenceAsync(account, lessons, message);
        }
        else
        {
            var client = await _apiClientFactory.GetAuthenticatedAsync(account);

            foreach (var lesson in lessons)
            {
                var request = new JustifyLessonRequest(message, lesson.LessonClassId, account.Pupil.Id, account.Login.Id);

                await client.PostAsync(JustifyLessonRequest.ApiEndpoint, request);
            }
        }

        foreach (var lesson in lessons)
        {
            ForgetLastSync(GetTimetableResourceKey(account, lesson.Date));
        }
    }

    private static string GetTimetableResourceKey(Account account, DateTime monthAndYear)
        => $"Lessons_{account.Id}_{monthAndYear.Month}_{monthAndYear.Year}";

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);
}