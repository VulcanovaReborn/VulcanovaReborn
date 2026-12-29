using System;
using System.Diagnostics;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using ReactiveUI;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Attendance.Report;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Timetable;
using Vulcanova.Features.Timetable.Changes;

namespace Vulcanova.Core.NativeWidgets;

public sealed class NativeWidgetUpdateDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly AccountContext _accountContext;

    public NativeWidgetUpdateDispatcher(IServiceProvider serviceProvider, AccountContext accountContext)
    {
        _serviceProvider = serviceProvider;
        _accountContext = accountContext;
    }

    public void Setup()
    {
        var activeAccountUpdates = _accountContext.WhenAnyValue(ctx => ctx.Account)
            .Skip(1)
            .Select(account => account?.Id)
            .DistinctUntilChanged()
            .Select(accountId => (Func<Task>)(() => ShowAccountAsync(accountId)));

        Observable.Merge(
                activeAccountUpdates,
                UpdatesAfter<AttendanceReportUpdatedEvent>(),
                UpdatesAfter<TimetableUpdatedEvent>(),
                UpdatesAfter<TimetableChangesUpdatedEvent>())
            .ObserveOn(RxSchedulers.TaskpoolScheduler)
            .Select(update => Observable.FromAsync(() => RunSafelyAsync(update)))
            .Concat()
            .Subscribe();
    }

    private IObservable<Func<Task>> UpdatesAfter<TEvent>() where TEvent : UonetDataUpdatedEvent =>
        MessageBus.Current.Listen<TEvent>().Select(@event => (Func<Task>)(() => UpdateWidgetAsync(@event)));

    private async Task ShowAccountAsync(int? accountId)
    {
        if (accountId is not { } id)
        {
            GetService<INativeWidgetProxy>()?.ClearWidgets();
            return;
        }

        var reports = await GetService<IAttendanceReportRepository>().GetAttendanceReportsAsync(id);

        await UpdateWidgetAsync(new AttendanceReportUpdatedEvent(id, reports.ToArray().CalculateOverallAttendance()));
        await UpdateWidgetAsync(new TimetableUpdatedEvent(id, IsSynced: false));
    }

    private async Task UpdateWidgetAsync<TEvent>(TEvent @event) where TEvent : UonetDataUpdatedEvent
    {
        if (@event.AccountId == _accountContext.Account?.Id && GetService<IWidgetUpdater<TEvent>>() is { } updater)
        {
            await updater.Handle(@event);
        }
    }

    private static async Task RunSafelyAsync(Func<Task> update)
    {
        try
        {
            await update();
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Failed to update the widgets: {exception}");
        }
    }

    private T GetService<T>() where T : class => (T)_serviceProvider.GetService(typeof(T));
}
