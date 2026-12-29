using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace Vulcanova.Core.Uonet;

public abstract class UonetResourceProvider
{
    private static readonly ConcurrentDictionary<string, Lazy<Task>> RunningSyncs = new();

    protected abstract TimeSpan OfflineDataLifespan { get; }

    protected static Task SyncOnceAsync(string key, Func<Task> sync) =>
        RunningSyncs.GetOrAdd(key, _ => new Lazy<Task>(async () =>
        {
            try
            {
                await sync();
            }
            finally
            {
                RunningSyncs.TryRemove(key, out Lazy<Task> _);
            }
        })).Value;

    protected bool ShouldSync(string resourceKey)
    {
        var lastSync = GetLastSync(resourceKey);

        return DateTime.UtcNow - lastSync > OfflineDataLifespan;
    }

    protected static DateTime GetLastSync(string resourceKey)
        => Preferences.Get($"LastSync_{resourceKey}", DateTime.MinValue);

    protected static void ForgetLastSync(string resourceKey)
        => Preferences.Remove($"LastSync_{resourceKey}");

    protected static void SetJustSynced(string resourceKey)
    {
        Preferences.Set($"LastSync_{resourceKey}", DateTime.UtcNow);
    }
}