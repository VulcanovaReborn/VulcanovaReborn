using Vulcanova.Core.Rx;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Attendance.Report;

public partial class AttendanceReportViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _disposables = new();

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<AttendanceReport>> _reports;
    private IReadOnlyCollection<AttendanceReport> Reports => _reports?.Value;

    public ReactiveCommand<int, Unit> SelectReport { get; }
    
    [Reactive]
    public partial AttendanceReport SelectedReport { get; private set; }

    private readonly ObservableAsPropertyHelper<IEnumerable<object>> _reportItems;
    public IEnumerable<object> ReportItems => _reportItems?.Value;

    public AttendanceReportViewModel(
        IAttendanceReportRepository attendanceReportRepository,
        AccountContext accountContext,
        AppSettings appSettings)
    {
        var fetchReports = ReactiveCommand.CreateFromObservable((Unit _) =>
            Observable.FromAsync(() => attendanceReportRepository.GetAttendanceReportsAsync(accountContext.Account.Id))
                .Select(items => Array.AsReadOnly(items.OrderBy(x => x.Subject.Name).ToArray()))
                .TakeUntilOtherAccount(accountContext));

        _reports = fetchReports.ToProperty(this, vm => vm.Reports);

        _reportItems = this.WhenAnyValue(vm => vm.Reports)
            .WhereNotNull()
            .CombineLatest(appSettings.WhenAnyValue(settings => settings.ShowAttendanceThreshold), CreateItems)
            .ToProperty(this, vm => vm.ReportItems);

        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(_ => Unit.Default)
            .Merge(MessageBus.Current.Listen<AttendanceReportUpdatedEvent>()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Where(e => e.AccountId == accountContext.Account?.Id)
                .Select(_ => Unit.Default))
            .InvokeCommandWhenReady(fetchReports)
            .DisposeWith(_disposables);

        SelectReport = ReactiveCommand.Create((int index) =>
        {
            SelectedReport = Reports.ElementAtOrDefault(index);
        });
    }

    private static IEnumerable<object> CreateItems(IReadOnlyCollection<AttendanceReport> reports, bool showsThreshold) =>
        reports.CalculateOverallAttendance() is { } overallAttendance
            ? reports.Select(object (report) => new AttendanceReportItem(report, showsThreshold)).Prepend(overallAttendance).ToArray()
            : [];

    public void Dispose() => _disposables.Dispose();
}