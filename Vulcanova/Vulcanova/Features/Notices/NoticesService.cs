using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LiteDB.Async;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Data;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Notices;

public sealed partial class NoticesService : ReactiveObject
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(10);

    private readonly LanternClient _client;
    private readonly LiteDatabaseAsync _db;
    private readonly IAccountRepository _accountRepository;
    private readonly JournalClientProvider _journal;
    private readonly SemaphoreSlim _storeSemaphore = new(1, 1);
    private readonly SemaphoreSlim _downloadSemaphore = new(1, 1);

    private DateTime _refreshedAt;

    [Reactive] public partial IReadOnlyList<Notice> Notices { get; private set; } = [];

    public NoticesService(LanternClient client, LiteDatabaseAsync db, IAccountRepository accountRepository,
        JournalClientProvider journal)
    {
        _client = client;
        _db = db;
        _accountRepository = accountRepository;
        _journal = journal;
    }

    public async Task RefreshAsync(bool force = false)
    {
        if (!_client.IsConfigured)
        {
            return;
        }

        await UpdateStoredAsync(() => Task.CompletedTask);

        var isRecent = (DateTime.UtcNow - _refreshedAt).Duration() < RefreshInterval;

        if (!force && isRecent || !await _downloadSemaphore.WaitAsync(0))
        {
            return;
        }

        try
        {
            var notices = await _client.GetNoticesAsync();
            await UpdateStoredAsync(() => ReplaceStoredAsync(notices));
            _refreshedAt = DateTime.UtcNow;
        }
        catch (Exception e) when (LanternClient.IsUnavailable(e))
        {
            // The app has to work the same without the server, so the stored notices stay.
        }
        finally
        {
            _downloadSemaphore.Release();
        }
    }

    public Task DismissAsync(Notice notice) => UpdateStoredAsync(async () =>
    {
        notice.IsDismissed = true;
        await _db.GetCollection<Notice>().UpdateAsync(notice);
    });

    private async Task UpdateStoredAsync(Func<Task> update)
    {
        await _storeSemaphore.WaitAsync();

        try
        {
            await update();
            await ShowStoredAsync();
        }
        finally
        {
            _storeSemaphore.Release();
        }
    }

    private async Task ReplaceStoredAsync(Notice[] notices)
    {
        var dismissedIds = (await _db.GetCollection<Notice>().FindAllAsync())
            .Where(x => x.IsDismissed)
            .Select(x => x.Id)
            .ToHashSet();

        for (var i = 0; i < notices.Length; i++)
        {
            notices[i].Order = i;
            notices[i].IsDismissed = notices[i].CanDismiss && dismissedIds.Contains(notices[i].Id);
        }

        await _db.ReplaceAsync(_ => true, notices);
    }

    private async Task ShowStoredAsync()
    {
        var stored = await _db.GetCollection<Notice>().FindAllAsync();
        var registers = await GetRegistersAsync();
        var notices = stored
            .Where(x => !x.IsDismissed && !(x.EndsAt?.ToUniversalTime() <= DateTime.UtcNow) && IsAddressedToUser(x.Audience, registers))
            .OrderBy(x => x.Order)
            .ToArray();

        await MainThread.InvokeOnMainThreadAsync(() => Notices = notices);
    }

    private async Task<HashSet<string>> GetRegistersAsync()
    {
        var registers = new HashSet<string>();

        foreach (var account in await _accountRepository.GetAccountsAsync())
        {
            if (!account.UsesJournalClient)
            {
                registers.Add(AccountBackends.Febe);
            }
            else if (_journal.IsAvailable
                && await _journal.Client.GetProviderAsync(account) is { } provider)
            {
                registers.Add(provider.Id);
            }
        }

        return registers;
    }

    private static bool IsAddressedToUser(NoticeAudience audience, HashSet<string> registers)
    {
        if (audience == null)
        {
            return true;
        }

        var platformName = DeviceInfo.Platform.ToString();

        return audience.AppVersion.Contains(AppInfo.VersionString)
            && (audience.Platforms is not { Length: > 0 } platforms || platforms.Any(x =>
                platformName.Equals(x.Name, StringComparison.OrdinalIgnoreCase) && x.Contains(DeviceInfo.VersionString)))
            && (audience.Registers is not { Length: > 0 } targets || targets.Any(registers.Contains));
    }
}
