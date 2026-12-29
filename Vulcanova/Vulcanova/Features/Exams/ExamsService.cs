using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api.Exams;

namespace Vulcanova.Features.Exams;

public class ExamsService : UonetResourceProvider, IExamsService
{
    private const int RecentDays = 30;

    private readonly IApiClientFactory _apiClientFactory;
    private readonly IMapper _mapper;
    private readonly IAccountRepository _accountRepository;
    private readonly IExamsRepository _examsRepository;
    private readonly JournalClientProvider _journal;

    public ExamsService(IApiClientFactory apiClientFactory, IMapper mapper,
        IAccountRepository accountRepository, IExamsRepository examsRepository,
        JournalClientProvider journal)
    {
        _apiClientFactory = apiClientFactory;
        _mapper = mapper;
        _accountRepository = accountRepository;
        _examsRepository = examsRepository;
        _journal = journal;
    }

    public IObservable<IEnumerable<Exam>> GetExamsByDateRange(int accountId, DateTime from, DateTime to,
        bool forceSync = false)
    {
        return Observable.Create<IEnumerable<Exam>>(async observer =>
        {
            var account = await _accountRepository.GetByIdAsync(accountId);

            var resourceKey = GetExamsResourceKey(account, from, to);

            var items = await _examsRepository.GetExamsForPupilAsync(account.Id, from, to);

            observer.OnNext(items);

            if (ShouldSync(resourceKey) || forceSync)
            {
                var fetchFrom = account.UsesJournalClient ? GetFetchStart(account, from) : DateTime.MinValue;

                await SyncOnceAsync(resourceKey, async () =>
                {
                    var onlineEntries = await FetchExamsAsync(account, fetchFrom);

                    await _examsRepository.UpdateExamsForPupilAsync(accountId, fetchFrom, onlineEntries);

                    SetJustSynced(resourceKey);
                });

                items = await _examsRepository.GetExamsForPupilAsync(account.Id, from, to);

                observer.OnNext(items);
            }

            observer.OnCompleted();
        });
    }

    private static DateTime GetFetchStart(Account account, DateTime viewedFrom)
    {
        var recent = DateTime.Today.AddDays(-RecentDays);
        var from = viewedFrom < recent ? viewedFrom.Date : recent;
        var (yearStart, _) = account.GetSchoolYearDuration();

        return from < yearStart ? yearStart : from;
    }

    private async Task<Exam[]> FetchExamsAsync(Account account, DateTime from)
    {
        if (account.UsesJournalClient)
        {
            return await _journal.Client.GetExamsAsync(account, from);
        }

        var query = new GetExamsByPupilQuery(account.Unit.Id, account.Pupil.Id, DateTime.MinValue, 500);

        var client =  await _apiClientFactory.GetAuthenticatedAsync(account);

        var response = await client.GetAsync(GetExamsByPupilQuery.ApiEndpoint, query);

        var entries = response.Envelope.Select(_mapper.Map<Exam>).ToArray();

        foreach (var entry in entries)
        {
            entry.Id.AccountId = account.Id;
        }

        return entries;
    }

    private static string GetExamsResourceKey(Account account, DateTime from, DateTime to)
        => $"Timetable_{account.Id}_{from.ToShortDateString()}_{to.ToLongDateString()}";

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);
}