using Vulcanova.Resources;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using DynamicData;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Data;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Attendance.Justification;
using Vulcanova.Features.Attendance.LessonDetails;
using Vulcanova.Features.Shared;
using Vulcanova.Uonet.Api.Auth;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Features.Attendance;

public partial class AttendanceDetailedViewModel : ViewModelBase, INavigatedAware
{
    public ReactiveCommand<bool, IReadOnlyDictionary<DateTime, List<LessonViewModel>>> GetAttendanceEntries { get; }

    public ReactiveCommand<AccountEntityId, Unit> ShowLessonDetails { get; }

    public ReactiveCommand<Unit, Unit> EnableJustificationMode { get; }
    public ReactiveCommand<Unit, Unit> DisableJustificationMode { get; }
    
    public ReactiveCommand<Unit, Unit> JustifyLessonsAttendance { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyDictionary<DateTime, List<LessonViewModel>>> _entries;
    private IReadOnlyDictionary<DateTime, List<LessonViewModel>> Entries => _entries?.Value;

    [Reactive] public partial IReadOnlyCollection<LessonViewModel> CurrentDayEntries { get; private set; }

    [Reactive] public partial DateTime SelectedDay { get; set; } = DateTime.Today;

    [Reactive] public partial bool JustificationMode { get; set; }


    private readonly ILessonsService _lessonsService;
    private bool _hasJustJustified;


    public AttendanceDetailedViewModel(
        ILessonsService lessonsService,
        AccountContext accountContext,
        CurrentDay currentDay,
        INavigationService navigationService) : base(navigationService)
    {
        _lessonsService = lessonsService;

        var currentEntriesSource = new SourceList<LessonViewModel>();

        // we can't rely solely on an ObservableCollection: https://github.com/xamarin/Xamarin.Forms/issues/14171
        // so we keep the SourceList reactive collection to keep track of 'justifiable' lessons
        // and the CurrentDayEntries IReadOnlyCollection for binding to the view
        // this way we don't hit the aforementioned XF bug
        // currentEntriesSource
        //     .Connect()
        //     .ObserveOn(RxSchedulers.MainThreadScheduler)
        //     .Bind(out _currentDayEntries)
        //     .Subscribe();

        GetAttendanceEntries = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            RefreshAfterJustification(GetEntries(accountContext.Account.Id, SelectedDay, forceSync)
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler))
                .TakeUntilOtherMonth(SelectedDay, this.WhenAnyValue(vm => vm.SelectedDay))
                .TakeUntilOtherAccount(accountContext));

        _entries = GetAttendanceEntries.ToProperty(this, vm => vm.Entries);

        ShowLessonDetails = ReactiveCommand.Create((AccountEntityId lessonId) =>
        {
            var entry = CurrentDayEntries.Single(g => g.Lesson.Id == lessonId);

            if (JustificationMode)
            {
                if (entry.Lesson.CanBeJustified)
                {
                    entry.IsSelected = !entry.IsSelected;
                }

                return default;
            }

            NavigationService.NavigateAsync(nameof(LessonDetailsView), ("Lesson", entry.Lesson));

            return Unit.Default;
        });

        var hasAnyJustifiable = currentEntriesSource
            .Connect()
            .AutoRefresh()
            .ToCollection()
            .Select(x => x.Any(l => l.Lesson.CanBeJustified));

        EnableJustificationMode = ReactiveCommand.Create((Unit _) => { JustificationMode = true; }, accountContext
            .WhenAnyValue(context => context.Account)
            .WhereNotNull()
            .Select(a => a.Capabilities.Contains(AccountCapabilities.JustificationsEnabled))
            .CombineLatest(hasAnyJustifiable, (x, y) => x && y)
            .CombineLatest(this.WhenAnyValue(vm => vm.JustificationMode), (x, y) => x && !y));

        DisableJustificationMode = ReactiveCommand.Create((Unit _) =>
            {
                foreach (var l in Entries.Values.SelectMany(l => l))
                {
                    l.IsSelected = false;
                }
                
                JustificationMode = false;
            },
            this.WhenAnyValue(vm => vm.JustificationMode));

        hasAnyJustifiable
            .Where(v => v == false)
            .BindTo(this, vm => vm.JustificationMode);

        var lastDate = SelectedDay;

        this.WhenAnyValue(vm => vm.SelectedDay)
            .Skip(1)
            .Subscribe((d) =>
            {
                if (Entries != null)
                {
                    foreach (var l in Entries.Values.SelectMany(l => l))
                    {
                        l.IsSelected = false;
                    }
                }

                if (Entries == null || lastDate.Month != d.Month || !Entries.TryGetValue(d.Date, out _))
                {
                    GetAttendanceEntries.Execute(false).SubscribeAndIgnoreErrors();
                }

                lastDate = d;
            });

        this.WhenAnyValue(vm => vm.Entries)
            .CombineLatest(this.WhenAnyValue(vm => vm.SelectedDay))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(tuple =>
            {
                var (entries, selectedDay) = tuple;

                if (entries != null && entries.TryGetValue(selectedDay, out var values))
                {
                    currentEntriesSource.Edit(items =>
                    {
                        items.Clear();
                        items.AddRange(values);
                    });
                    CurrentDayEntries = values.AsReadOnly();
                    return;
                }   

                currentEntriesSource.Edit(i => i.Clear());
                CurrentDayEntries = new List<LessonViewModel>().AsReadOnly();
            });

        var selectedAnyJustifiable = currentEntriesSource
            .Connect()
            .AutoRefresh(l => l.IsSelected)
            .ToCollection()
            .Select(x => x.Any(l => l.IsSelected));

        JustifyLessonsAttendance = ReactiveCommand.CreateFromTask(async (Unit _) =>
        {
            await navigationService.NavigateAsync(nameof(JustifyAbsenceView),
                new NavigationParameters
                {
                    {
                        nameof(JustifyAbsenceViewModel.Lessons),
                        CurrentDayEntries
                            .Where(e => e.IsSelected)
                            .Select(e => e.Lesson)
                    },
                    { KnownNavigationParameters.UseModalNavigation, true }
                });
        }, selectedAnyJustifiable);
        
        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(_ => false)
            .InvokeCommandWhenReady(GetAttendanceEntries)
            .DisposeWith(Disposables);

        currentDay.WhenPassed(() => SelectedDay)
            .Subscribe(day => SelectedDay = day)
            .DisposeWith(Disposables);
    }

    private IObservable<IReadOnlyDictionary<DateTime, List<LessonViewModel>>> GetEntries(int accountId,
        DateTime monthAndYear, bool forceSync = false)
    {
        return _lessonsService.GetLessonsByMonth(accountId, monthAndYear, forceSync)
            .Select(ToDictionary);
    }

    private IObservable<T> RefreshAfterJustification<T>(IObservable<T> entries)
    {
        if (!_hasJustJustified)
        {
            return entries;
        }

        _hasJustJustified = false;

        return entries.Catch((Exception exception) => Observable.Throw<T>(
            new ExceptionDescriptor(exception).Kind == ExceptionKind.SessionError
                ? exception
                : new InvalidOperationException(Strings.JustificationSentRefreshFailed, exception)));
    }

    private static IReadOnlyDictionary<DateTime, List<LessonViewModel>> ToDictionary(IEnumerable<Lesson> lessons)
    {
        return lessons
            .GroupBy(l => l.Date)
            .ToDictionary(g => g.Key, g => g.OrderBy(l => l.No).Select(l => new LessonViewModel(l, false)).ToList());
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        if (parameters.TryGetValue("didJustify", out bool reload) && reload)
        {
            DisableJustificationMode.Execute(default).Subscribe();
            _hasJustJustified = true;
            GetAttendanceEntries.Execute(true).SubscribeAndIgnoreErrors();
        }
    }
}

public partial class LessonViewModel : ReactiveObject
{
    public Lesson Lesson { get; }

    [Reactive]
    public partial bool IsSelected { get; set; }

    public LessonViewModel(Lesson lesson, bool isSelected)
    {
        Lesson = lesson;
        IsSelected = isSelected;
    }
}