using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Data;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Extensions;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Features.Exams.ExamDetails;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Exams;

public partial class ExamsViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IReadOnlyCollection<Exam>> GetExams { get; }
    public ReactiveCommand<AccountEntityId, Unit> ShowExamDetails { get; }
    public ReactiveCommand<Unit, Unit> AddExam { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<Exam>> _entries;
    public IReadOnlyCollection<Exam> Entries => _entries?.Value;

    [Reactive] public partial IReadOnlyCollection<Exam> CurrentWeekEntries { get; private set; }
    [Reactive] public partial DateTime SelectedDay { get; set; } = DateTime.Today;
    [Reactive] public partial Exam SelectedExam { get; set; }
    
    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    private readonly IExamsService _examsService;

    public ExamsViewModel(
        IExamsService examsService,
        AccountContext accountContext,
        CurrentDay currentDay,
        AccountAwarePageTitleViewModel accountViewModel,
        INavigationService navigationService) : base(navigationService)
    {
        _examsService = examsService;

        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        GetExams = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            GetEntries(accountContext.Account.Id, SelectedDay, forceSync)
                .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                .TakeUntilOtherMonth(SelectedDay, this.WhenAnyValue(vm => vm.SelectedDay))
                .TakeUntilOtherAccount(accountContext));

        _entries = GetExams.ToProperty(this, vm => vm.Entries);
            
        ShowExamDetails = ReactiveCommand.Create((AccountEntityId lessonId) =>
        {
            SelectedExam = CurrentWeekEntries?.First(g => g.Id == lessonId);

            navigationService.NavigateAsync(nameof(ExamDetailsView), (nameof(ExamDetailsView.Exam), SelectedExam));

            return Unit.Default;
        });

        AddExam = ReactiveCommand.CreateFromTask(async () =>
        {
            await navigationService.NavigateAsync(nameof(CustomEntryView), new NavigationParameters
            {
                { nameof(CustomEntryKind), CustomEntryKind.Exam },
                { nameof(CustomEntryViewModel.Deadline), SelectedDay },
                { KnownNavigationParameters.UseModalNavigation, true }
            });
        });

        MessageBus.Current.Listen<CustomEntriesChangedEvent>()
            .Select(_ => false)
            .InvokeCommandWhenReady(GetExams)
            .DisposeWith(Disposables);

        var lastDate = SelectedDay;

        this.WhenAnyValue(vm => vm.SelectedDay)
            .Skip(1)
            .Subscribe((d) =>
            {
                if (Entries == null || lastDate.Month != d.Month)
                {
                    GetExams.Execute(false).SubscribeAndIgnoreErrors();
                }

                lastDate = d;
            });

        this.WhenAnyValue(vm => vm.Entries)
            .WhereNotNull()
            .CombineLatest(this.WhenAnyValue(vm => vm.SelectedDay))
            .Subscribe(tuple =>
            {
                var (entries, selectedDay) = tuple;

                var monday = selectedDay.LastMonday();
                var sunday = selectedDay.NextSunday();

                CurrentWeekEntries = entries.Where(e => e.Deadline >= monday && e.Deadline.Date <= sunday)
                    .ToImmutableList();
            });
        
        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(_ => false)
            .InvokeCommandWhenReady(GetExams)
            .DisposeWith(Disposables);

        currentDay.WhenPassed(() => SelectedDay)
            .Subscribe(day => SelectedDay = day)
            .DisposeWith(Disposables);
    }

    private IObservable<IReadOnlyCollection<Exam>> GetEntries(int accountId, DateTime date, bool forceSync = false)
    {
        var (firstDay, lastDay) = date.GetMondayOfFirstWeekAndSundayOfLastWeekOfMonth();

        return _examsService.GetExamsByDateRange(accountId, firstDay, lastDay, forceSync)
            .Select(e => Array.AsReadOnly(e.ToArray()));
    }
}