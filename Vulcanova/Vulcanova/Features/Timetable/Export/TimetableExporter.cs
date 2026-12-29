using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using Prism.Services;
using Vulcanova.Extensions;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Resources;

namespace Vulcanova.Features.Timetable.Export;

using Timetable = IReadOnlyDictionary<DateTime, IReadOnlyCollection<TimetableListEntry>>;

public sealed class TimetableExporter
{
    private readonly ITimetableProvider _timetableProvider;
    private readonly IPageDialogService _dialogService;

    public TimetableExporter(ITimetableProvider timetableProvider, IPageDialogService dialogService)
    {
        _timetableProvider = timetableProvider;
        _dialogService = dialogService;
    }

    public async Task ExportAsync(Account account, DateTime selectedDay)
    {
        var week = await GetWeekAsync(account.Id, selectedDay.Date.LastMonday(), selectedDay.Date.NextSunday());

        if (week.Days.Count == 0)
        {
            await _dialogService.DisplayAlertAsync(Strings.TimetableExport, Strings.TimetableExportEmpty, "OK");
            return;
        }

        var owner = string.Join(", ", new[] { $"{account.Pupil.FirstName} {account.Pupil.Surname}", account.ClassDisplay }
            .Where(x => !string.IsNullOrWhiteSpace(x)));
        var pdf = await Task.Run(() => TimetablePdfGenerator.Generate(week, Strings.TimetableTabTitle, owner));
        var file = Path.Combine(FileSystem.CacheDirectory, $"{Strings.TimetableTabTitle}.pdf");

        await File.WriteAllBytesAsync(file, pdf);

        await Share.RequestAsync(new ShareFileRequest
        {
            Title = Strings.TimetableExport,
            File = new ShareFile(file, "application/pdf")
        });
    }

    private async Task<TimetableWeek> GetWeekAsync(int accountId, DateTime from, DateTime to)
    {
        var days = new Dictionary<DateTime, IReadOnlyCollection<TimetableListEntry>>();

        for (var month = from.AlignToStartOfMonth(); month <= to; month = month.AddMonths(1))
        {
            foreach (var (day, entries) in await GetMonthAsync(accountId, month))
            {
                if (day >= from && day <= to && day.Month == month.Month && entries.Count > 0)
                {
                    days[day] = entries;
                }
            }
        }

        return new TimetableWeek(from, days);
    }

    private async Task<Timetable> GetMonthAsync(int accountId, DateTime month)
    {
        Timetable stored = null;

        try
        {
            return await _timetableProvider.GetEntries(accountId, month).Do(timetable => stored = timetable);
        }
        catch (Exception) when (stored?.Count > 0)
        {
            return stored;
        }
    }
}
