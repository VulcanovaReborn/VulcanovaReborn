using System;
using System.Threading.Tasks;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Uonet.Api.LuckyNumber;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.LuckyNumber;

public class LuckyNumberService : ILuckyNumberService
{
    private readonly IApiClientFactory _apiClientFactory;
    private readonly IAccountRepository _accountRepository;
    private readonly ILuckyNumberRepository _luckyNumberRepository;
    private readonly JournalClientProvider _journal;

    public LuckyNumberService(
        IApiClientFactory apiClientFactory,
        IAccountRepository accountRepository,
        ILuckyNumberRepository luckyNumberRepository,
        JournalClientProvider journal)
    {
        _apiClientFactory = apiClientFactory;
        _accountRepository = accountRepository;
        _luckyNumberRepository = luckyNumberRepository;
        _journal = journal;
    }

    public async Task<LuckyNumber> GetLuckyNumberAsync(int accountId, DateTime dateTime)
    {
        var account = await _accountRepository.GetByIdAsync(accountId);

        var luckyNumber = await _luckyNumberRepository.FindForAccountAndConstituentAsync(
            accountId,
            account.ConstituentUnit.Id, 
            dateTime);

        if (luckyNumber != null)
        {
            return luckyNumber;
        }

        if (account.UsesJournalClient)
        {
            return await FetchJournalLuckyNumberAsync(account);
        }

        var result = await FetchLuckyNumberAsync(account, dateTime);

        luckyNumber = new LuckyNumber
        {
            AccountId = accountId,
            ConstituentId = account.ConstituentUnit.Id,
            Date = result.Day,
            Number = result.Number
        };

        await _luckyNumberRepository.AddAsync(luckyNumber);

        return luckyNumber;
    }

    public Task<bool> IsUsedBySchoolAsync(Account account) =>
        _luckyNumberRepository.HasAnyNumberSinceAsync(account.Id, account.GetSchoolYearDuration().Start);

    private async Task<LuckyNumber> FetchJournalLuckyNumberAsync(Account account)
    {
        var luckyNumber = new LuckyNumber
        {
            AccountId = account.Id,
            ConstituentId = account.ConstituentUnit.Id,
            Date = DateTime.Today,
            Number = await _journal.Client.GetLuckyNumberAsync(account) ?? 0
        };

        if (luckyNumber.Number != 0)
        {
            await _luckyNumberRepository.AddAsync(luckyNumber);
        }

        return luckyNumber;
    }

    private async Task<LuckyNumberPayload> FetchLuckyNumberAsync(Account account, DateTime dateTime)
    {
        var apiClient = await _apiClientFactory.GetAuthenticatedAsync(account);

        var query = new GetLuckyNumberQuery(account.ConstituentUnit.Id, dateTime);

        var result = await apiClient.GetAsync(GetLuckyNumberQuery.ApiEndpoint, query);

        return result.Envelope;
    }
}