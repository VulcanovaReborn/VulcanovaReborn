using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Analytics;

public sealed class AccountBackends
{
    public const string Febe = "febe";

    private readonly IAccountRepository _accountRepository;
    private readonly JournalClientProvider _journal;

    public AccountBackends(IAccountRepository accountRepository, JournalClientProvider journal)
    {
        _accountRepository = accountRepository;
        _journal = journal;
    }

    public async Task<string[]> GetAsync()
    {
        var backends = new HashSet<string>();

        foreach (var account in await _accountRepository.GetAccountsAsync())
        {
            var backend = !account.UsesJournalClient ? Febe
                : _journal.IsAvailable ? await _journal.Client.GetBackendAsync(account)
                : null;

            if (backend != null)
            {
                backends.Add(backend);
            }
        }

        return backends.Order().ToArray();
    }
}
