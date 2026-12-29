using System.Collections.Generic;
using System.Threading.Tasks;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Auth;

public interface IAuthenticationService
{
    Task<Account[]> AuthenticateWithTokenAsync(string token, string pin, string instanceUrl);
    Task<Account[]> AuthenticateWithFebeAsync(string instanceUrl);
    Task<Account[]> AuthenticateWithProviderAsync(JournalProvider provider, IReadOnlyDictionary<string, string> fields);
}