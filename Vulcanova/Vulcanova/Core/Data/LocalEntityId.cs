using System.Threading;
using Microsoft.Maui.Storage;

namespace Vulcanova.Core.Data;

public static class LocalEntityId
{
    private const string PreferencesKey = "NextLocalEntityId";
    private const int BlockSize = 10_000;

    private static readonly Lock Lock = new();
    private static int _next;
    private static int _limit;

    public static AccountEntityId Create(int accountId)
    {
        lock (Lock)
        {
            if (_next == _limit)
            {
                _next = Preferences.Get(PreferencesKey, 1);
                _limit = _next + BlockSize;
                Preferences.Set(PreferencesKey, _limit);
            }

            return new AccountEntityId { VulcanId = _next++, AccountId = accountId };
        }
    }
}
