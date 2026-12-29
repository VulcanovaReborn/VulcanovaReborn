using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Reactive;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Timetable.Export;

namespace Vulcanova.Features.Timetable;

public partial class TimetableViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IReadOnlyDictionary<DateTime, IReadOnlyCollection<TimetableListEntry>>>
        GetTimetableEntries { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyDictionary<DateTime, IReadOnlyCollection<TimetableListEntry>>> _entries;
    public IReadOnlyDictionary<DateTime, IReadOnlyCollection<TimetableListEntry>> Entries => _entries?.Value;

    [Reactive] public partial IEnumerable<TimetableListEntry> CurrentDayEntries { get; private set; }
    [Reactive] public partial DateTime SelectedDay { get; set; } = DateTime.Today;

    public ReactiveCommand<TimetableListEntry, Unit> ShowEntryDetails { get; }
    public ReactiveCommand<Unit, Unit> Export { get; }

    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    public TimetableViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        AccountAwarePageTitleViewModel accountViewModel,
        ITimetableProvider timetableProvider,
        CurrentDay currentDay,
        TimetableExporter timetableExporter) : base(navigationService)
    {
        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        GetTimetableEntries = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            timetableProvider.GetEntries(accountContext.Account.Id, SelectedDay, forceSync)
                .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                .TakeUntilOtherMonth(SelectedDay, this.WhenAnyValue(vm => vm.SelectedDay))
                .TakeUntilOtherAccount(accountContext));

        _entries = GetTimetableEntries.ToProperty(this, vm => vm.Entries);

        var lastDate = SelectedDay;

        this.WhenAnyValue(vm => vm.SelectedDay)
            .Skip(1)
            .Subscribe((d) =>
            {
                if (Entries == null || lastDate.Month != d.Month || !Entries.TryGetValue(d.Date, out _))
                {
                    GetTimetableEntries.Execute(false).SubscribeAndIgnoreErrors();
                }

                lastDate = d;
            });

        this.WhenAnyValue(vm => vm.Entries)
            .CombineLatest(this.WhenAnyValue(vm => vm.SelectedDay))
            .Subscribe(tuple =>
            {
                var (entries, selectedDay) = tuple;

                if (entries != null && entries.TryGetValue(selectedDay, out var values))
                {
                    CurrentDayEntries = values;
                    return;
                }

                CurrentDayEntries = null;
            });

        ShowEntryDetails = ReactiveCommand.CreateFromTask(async (TimetableListEntry entry) =>
        {
            await navigationService.NavigateAsync(nameof(TimetableEntryDetailsView),
                (nameof(TimetableEntryDetailsView.TimetableEntry), entry));

            return Unit.Default;
        });

        Export = ReactiveCommand.CreateFromTask(() => timetableExporter.ExportAsync(accountContext.Account, SelectedDay));

        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(_ => false)
            .InvokeCommandWhenReady(GetTimetableEntries)
            .DisposeWith(Disposables);

        currentDay.WhenPassed(() => SelectedDay)
            .Subscribe(day => SelectedDay = day)
            .DisposeWith(Disposables);
    }
}