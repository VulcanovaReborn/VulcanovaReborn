using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Core.NativeWidgets;
using Vulcanova.Core.Uonet;
using Vulcanova.Extensions;
using Vulcanova.Features.Auth;
using Vulcanova.Features.Timetable.Changes;

namespace Vulcanova.Features.Timetable.NativeWidget;

public sealed class TimetableWidgetUpdater : IWidgetUpdater<TimetableUpdatedEvent>, IWidgetUpdater<TimetableChangesUpdatedEvent>
{
    private readonly IAccountRepository _accountRepository;
    private readonly ITimetableEntryRepository _timetableEntryRepository;
    private readonly ITimetableChangesRepository _timetableChangesRepository;
    private readonly INativeWidgetProxy _widgetProxy;

    public TimetableWidgetUpdater(
        IAccountRepository accountRepository,
        ITimetableChangesRepository timetableChangesRepository,
        ITimetableEntryRepository timetableEntryRepository,
        INativeWidgetProxy widgetProxy)
    {
        _accountRepository = accountRepository;
        _timetableChangesRepository = timetableChangesRepository;
        _timetableEntryRepository = timetableEntryRepository;
        _widgetProxy = widgetProxy;
    }

    public async Task Handle(TimetableUpdatedEvent message)
    {
        await UpdateWidgetAsync(message.AccountId, message.IsSynced);
    }

    public async Task Handle(TimetableChangesUpdatedEvent message)
    {
        await UpdateWidgetAsync(message.AccountId);
    }

    private async Task UpdateWidgetAsync(int accountId, bool isSynced = true)
    {
        var now = DateTime.Now;

        if (await _accountRepository.GetByIdAsync(accountId) is not { } account)
        {
            return;
        }

        var changes = await _timetableChangesRepository.GetEntriesForPupilAsync(accountId, account.Pupil.Id, now);
        var timetableEntries = await _timetableEntryRepository.GetEntriesForPupilAsync(accountId, account.Pupil.Id,
            now.AlignToStartOfMonth(), now.AlignToEndOfMonth());

        var timetable = TimetableBuilder.BuildTimetable(timetableEntries.ToArray(), changes.ToArray());
        var knownDays = isSynced || timetable.Count > 0 ? 7 : 0;

        var timetableForNext7Days =
            Enumerable.Range(0, knownDays).Select(d => now.AddDays(d))
                .Select(d =>
                {
                    var key = d.Date;
                    var lessons = timetable.ContainsKey(key)
                        ? timetable[key].Select(TimetableWidgetUpdateDataModel.FromTimetableListEntry)
                        : Array.Empty<TimetableWidgetUpdateDataModel>();

                    return new KeyValuePair<DateTime, IEnumerable<TimetableWidgetUpdateDataModel>>(key, lessons);
                });

        _widgetProxy.UpdateWidgetState(INativeWidgetProxy.NativeWidget.Timetable, timetableForNext7Days);
    }
}