using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using AutoMapper;
using Period = Vulcanova.Features.Shared.Period;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api.Auth;

namespace Vulcanova.Features.Auth;

public class AccountSyncService : UonetResourceProvider, IAccountSyncService
{
    private readonly AccountContext _accountContext;
    private readonly IApiClientFactory _apiClientFactory;
    private readonly AccountRepository _accountRepository;
    private readonly IMapper _mapper;
    private readonly JournalClientProvider _journal;

    private const string ResourceKey = "AccountsSync";

    public AccountSyncService(AccountContext accountContext,
        IApiClientFactory apiClientFactory,
        AccountRepository accountRepository,
        IMapper mapper,
        JournalClientProvider journal)
    {
        _accountContext = accountContext;
        _apiClientFactory = apiClientFactory;
        _accountRepository = accountRepository;
        _mapper = mapper;
        _journal = journal;
    }

    public async Task SyncAccountsIfRequiredAsync()
    {
        if (!ShouldSync(ResourceKey)) return;

        var accounts = await _accountRepository.GetAccountsAsync();

        var failures = new List<Exception>();

        foreach (var account in accounts.Where(x => x.UsesJournalClient && _journal.IsAvailable))
        {
            await CollectFailureAsync(() => SyncJournalAccountAsync(account), failures);
        }

        var accountsGroupedByLoginId = accounts
            .Where(x => !x.UsesJournalClient && x.Login != null && x.Periods is { Count: > 0 })
            .GroupBy(x => x.Login.Id);

        foreach (var accountsGroup in accountsGroupedByLoginId)
        {
            await CollectFailureAsync(() => SyncAccountsGroupAsync(accountsGroup), failures);
        }

        var expiredSession = failures.FirstOrDefault(IsExpiredSession);

        if (failures.All(IsExpiredSession))
        {
            SetJustSynced(ResourceKey);
        }

        if (failures.Count > 0)
        {
            ExceptionDispatchInfo.Throw(expiredSession ?? failures[0]);
        }
    }

    private static bool IsExpiredSession(Exception exception) =>
        exception is JournalException { Code: JournalErrorCode.SessionExpired };

    private static async Task CollectFailureAsync(Func<Task> sync, List<Exception> failures)
    {
        try
        {
            await sync();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
    }

    private async Task SyncJournalAccountAsync(Account account)
    {
        if (!await _journal.Client.RefreshAccountAsync(account)) return;

        account.IsActive = account.Id == _accountContext.Account?.Id;

        await _accountRepository.UpdateAccountAsync(account);

        if (account.IsActive)
        {
            _accountContext.Account = account;
        }
    }

    private async Task SyncAccountsGroupAsync(IGrouping<int, Account> accountsGroup)
    {
        var client = await _apiClientFactory.GetAuthenticatedAsync(accountsGroup.First());
        
        var newAccounts = await client.GetAsync(
            // when querying the unit API contrary to the instance API,
            // the /api prefix has to be omitted, thus [4..] to omit the "api/" prefix
            RegisterHebeClientQuery.ApiEndpoint[4..],
            new RegisterHebeClientQuery());
        
        foreach (var acc in accountsGroup)
        {
            var newAccount = newAccounts.Envelope.FirstOrDefault(x => x.Login.Id == acc.Login.Id && (acc.CaretakerId == null || acc.CaretakerId == x.CaretakerId));

            if (newAccount?.Periods is not { Length: > 0 }) continue;

            var currentPeriodsIds = acc.Periods.Select(y => y.Id);

            // in some rare cases, the data will contain duplicated periods
            var deduplicatedNewPeriods = newAccount.Periods.GroupBy(p => p.Id).Select(g => g.First()).ToArray();

            var periodsChanged = deduplicatedNewPeriods.Any(x => !currentPeriodsIds.Contains(x.Id));

            if (!periodsChanged)
            {
                var newCurrentPeriod = deduplicatedNewPeriods.Single(x => x.Current);
                var oldCurrentPeriod = acc.Periods.Single(x => x.Current);

                periodsChanged = newCurrentPeriod.Id != oldCurrentPeriod.Id;
            }

            if (periodsChanged)
            {
                acc.Periods = deduplicatedNewPeriods.Select(_mapper.Map<Period>).ToList();
            }

            acc.PupilNumber = newAccount.Journal.PupilNumber;
            acc.Capabilities = newAccount.Capabilities;

            await _accountRepository.UpdateAccountAsync(acc);

            // is it the active account?
            if (_accountContext.Account?.Id == acc.Id)
            {
                _accountContext.Account = acc;
            }
        }
    }

    protected override TimeSpan OfflineDataLifespan => TimeSpan.FromDays(1);
}