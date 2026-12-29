using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using AutoMapper;
using ReactiveUI;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api;
using Vulcanova.Uonet.Api.Homework;

namespace Vulcanova.Features.Homework;

public class HomeworkService : UonetResourceProvider, IHomeworkService
{
    private const int RecentDays = 60;

    private readonly ApiClientFactory _apiClientFactory;
    private readonly IMapper _mapper;
    private readonly IAccountRepository _accountRepository;
    private readonly IHomeworkRepository _homeworksRepository;
    private readonly JournalClientProvider _journal;
        
    public HomeworkService(ApiClientFactory apiClientFactory, IMapper mapper, IAccountRepository accountRepository, IHomeworkRepository homeworksRepository, JournalClientProvider journal)
    {
        _apiClientFactory = apiClientFactory;
        _mapper = mapper;
        _accountRepository = accountRepository;
        _homeworksRepository = homeworksRepository;
        _journal = journal;
    }

    public IObservable<IEnumerable<Homework>> GetHomework(int accountId, int periodId,
        bool forceSync = false)
    {
        return Observable.Create<IEnumerable<Homework>>(async observer =>
        {
            var account = await _accountRepository.GetByIdAsync(accountId);

            var resourceKey = GetHomeworkResourceKey(account, periodId);

            var items = await _homeworksRepository.GetHomeworkForPupilAsync(account.Id, account.Pupil.Id);
                
            observer.OnNext(items);

            if (ShouldSync(resourceKey) || forceSync)
            {
                var fetchFrom = account.UsesJournalClient
                    ? GetFetchStart(account, isFull: forceSync || items.All(h => h.IsCustom))
                    : DateTime.MinValue;

                await SyncOnceAsync($"{resourceKey}_{fetchFrom:yyyy-MM-dd}", async () =>
                {
                    var onlineEntities = await FetchHomework(account, periodId, accountId, fetchFrom);

                    await _homeworksRepository.UpdateHomeworkEntriesAsync(onlineEntities, account.Id, fetchFrom);

                    SetJustSynced(resourceKey);
                });

                items = await _homeworksRepository.GetHomeworkForPupilAsync(account.Id, account.Pupil.Id);
                    
                observer.OnNext(items);
            }
                
            observer.OnCompleted();
        });
    }

    public async Task SetCompletedAsync(Homework homework, bool isCompleted)
    {
        await _homeworksRepository.SetCompletedAsync(homework, isCompleted);

        homework.IsCompleted = isCompleted;
        MessageBus.Current.SendMessage(new HomeworkCompletionChangedEvent(homework));
    }

    private static DateTime GetFetchStart(Account account, bool isFull)
    {
        var recent = DateTime.Today.AddDays(-RecentDays);
        var (yearStart, _) = account.GetSchoolYearDuration();

        return isFull || recent < yearStart ? yearStart : recent;
    }

    private async Task<Homework[]> FetchHomework(Account account, int periodId, int accountId, DateTime from)
    {
        if (account.UsesJournalClient)
        {
            return await _journal.Client.GetHomeworkAsync(account, from);
        }

        var query = new GetHomeworkByPupilQuery(account.Pupil.Id, periodId, DateTime.MinValue);

        var client = await _apiClientFactory.GetAuthenticatedAsync(account);

        var response = client.GetAllAsync(GetHomeworkByPupilQuery.ApiEndpoint, query);

        var entries = await response.Select(_mapper.Map<Homework>).ToArrayAsync();

        foreach (var entry in entries)
        {
            entry.Id.AccountId = accountId;
        }

        return entries;
    }

    private static string GetHomeworkResourceKey(Account account, int periodId)
        => $"Homeworks_{account.Id}_{periodId}";

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromHours(1);
}