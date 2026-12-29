using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Prism.Navigation;
using Vulcanova.Core.Journal;
using Vulcanova.Core.Layout;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Auth.Intro;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Auth;

public sealed class AccountsManager
{
    private readonly IAccountRepository _accountRepository;
    private readonly AccountContext _accountContext;
    private readonly INavigationService _navigationService;
    private readonly IEnumerable<IHasAccountRemovalCleanup> _accountRemovalCleanupHooks;
    private readonly JournalClientProvider _journal;
    private readonly ExpiredAccountContentKeeper _contentKeeper;

    public AccountsManager(IAccountRepository accountRepository, INavigationService navigationService, AccountContext accountContext, IEnumerable<IHasAccountRemovalCleanup> accountRemovalCleanupHooks, JournalClientProvider journal, ExpiredAccountContentKeeper contentKeeper)
    {
        _accountRepository = accountRepository;
        _navigationService = navigationService;
        _accountContext = accountContext;
        _accountRemovalCleanupHooks = accountRemovalCleanupHooks;
        _journal = journal;
        _contentKeeper = contentKeeper;
    }

    public async Task OpenAccountAndMarkAsCurrentAsync(int accountId, bool navigateToHomePage = true)
    {
        var accounts = await _accountRepository.GetAccountsAsync();

        foreach (var account in accounts)
        {
            account.IsActive = account.Id == accountId;
        }

        await _accountRepository.UpdateAccountsAsync(accounts);

        _accountContext.Account = accounts.Single(acc => acc.IsActive);

        if (navigateToHomePage)
        {
            var result = await _navigationService.NavigateAsync("/MainNavigationPage/HomeTabbedPage");
            if (!result.Success && result.Exception != null)
            {
                throw result.Exception;
            }
        }
    }

    public async Task AddAccountsAsync(IReadOnlyCollection<Account> accounts)
    {
        var existing = await _accountRepository.GetAccountsAsync();
        var replaced = new List<Account>();

        var replacedIds = new HashSet<int>();

        foreach (var requiresSameClass in new[] { true, false })
        {
            foreach (var account in accounts.Where(x => !replacedIds.Contains(x.Id)))
            {
                var candidates = existing.Except(replaced)
                    .Where(x => !requiresSameClass || x.ClassDisplay == account.ClassDisplay);

                if (await FindSignedInAsync(account, candidates) is { } signedIn)
                {
                    account.Id = signedIn.Id;
                    account.IsActive = signedIn.IsActive;
                    replaced.Add(signedIn);
                    replacedIds.Add(signedIn.Id);
                }
            }
        }

        await _accountRepository.UpdateAccountsAsync(accounts.Where(x => replacedIds.Contains(x.Id)));
        await _accountRepository.AddAccountsAsync(accounts.Where(x => !replacedIds.Contains(x.Id)));

        foreach (var account in accounts)
        {
            await _contentKeeper.RestoreAsync(account);
        }

        await SignOutUnusedSessionsAsync(replaced, existing.Except(replaced).Concat(accounts));
    }

    private async Task<Account> FindSignedInAsync(Account account, IEnumerable<Account> existing)
    {
        foreach (var candidate in existing.Where(account.BelongsToSamePersonAs))
        {
            if (!account.UsesJournalClient || await _journal.Client.IsSameLoginAsync(account, candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    public async Task RemoveExpiredAccountsAsync(Exception exception)
    {
        if (exception is JournalException journalException)
        {
            await DeleteAccountsAsync(x => x.UsesJournalClient && x.JournalSessionId == journalException.SessionId,
                keepUserContent: true);
            return;
        }

        var candidates = (await _accountRepository.GetAccountsAsync()).Where(x => !x.UsesJournalClient).ToArray();
        var expired = candidates.FirstOrDefault(x => x.IsActive) ?? (candidates.Length == 1 ? candidates[0] : null);

        if (expired != null)
        {
            await DeleteAccountsAsync(x => x.Id == expired.Id, keepUserContent: true);
        }
    }

    public Task DeleteAccountAsync(int accountId) => DeleteAccountsAsync(x => x.Id == accountId);

    private async Task DeleteAccountsAsync(Func<Account, bool> shouldDelete, bool keepUserContent = false)
    {
        var accounts = await _accountRepository.GetAccountsAsync();
        var deleted = accounts.Where(shouldDelete).ToArray();
        var remaining = accounts.Except(deleted).ToArray();

        foreach (var account in deleted)
        {
            if (keepUserContent)
            {
                await _contentKeeper.SetAsideAsync(account);
            }

            await _accountRepository.DeleteByIdAsync(account.Id);
            await CleanUpAfterRemovalAsync(account.Id);
        }

        if (remaining.Length == 0)
        {
            await _navigationService.NavigateAsync(
                $"/{nameof(OnboardingNavigationPage)}/{nameof(IntroView)}",
                new NavigationParameters { { KnownNavigationParameters.UseModalNavigation, false } });
            _accountContext.Account = null;
        }
        else if (remaining.All(x => x.Id != _accountContext.Account?.Id))
        {
            await OpenAccountAndMarkAsCurrentAsync(remaining[0].Id);
        }

        await SignOutUnusedSessionsAsync(deleted, remaining);
    }

    private async Task CleanUpAfterRemovalAsync(int accountId)
    {
        try
        {
            await Task.WhenAll(_accountRemovalCleanupHooks.Select(h => h.DoPostRemovalCleanUpAsync(accountId)));
        }
        catch
        {
            // ignored
        }
    }

    private async Task SignOutUnusedSessionsAsync(IEnumerable<Account> deleted, IEnumerable<Account> remaining)
    {
        if (!_journal.IsAvailable) return;

        var unusedSessions = deleted
            .Where(x => x.UsesJournalClient)
            .Select(x => x.JournalSessionId)
            .Except(remaining.Select(x => x.JournalSessionId));

        foreach (var sessionId in unusedSessions)
        {
            await _journal.Client.SignOutAsync(sessionId);
        }
    }
}
