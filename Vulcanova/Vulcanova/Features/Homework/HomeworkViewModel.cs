using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Reactive;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Data;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Core.Uonet;
using Vulcanova.Extensions;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Features.Homework.HomeworkDetails;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Homework
{
    public partial class HomeworkViewModel : ViewModelBase
    {
        public ReactiveCommand<bool, IReadOnlyCollection<Homework>> GetHomeworkEntries { get; }
        public ReactiveCommand<AccountEntityId, Unit> ShowHomeworkDetails { get; }
        public ReactiveCommand<Unit, Unit> AddHomework { get; }
        public ReactiveCommand<Homework, Unit> ToggleCompleted { get; }
        
        private readonly ObservableAsPropertyHelper<IReadOnlyCollection<Homework>> _entries;
        public IReadOnlyCollection<Homework> Entries => _entries?.Value;

        [Reactive] public partial IReadOnlyCollection<Homework> CurrentWeekEntries { get; private set; }
        [Reactive] public partial DateTime SelectedDay { get; set; } = DateTime.Today;

        [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

        private readonly IHomeworkService _homeworksService;

        public HomeworkViewModel(
            IHomeworkService homeworksService,
            AccountContext accountContext,
            CurrentDay currentDay,
            AccountAwarePageTitleViewModel accountViewModel,
            INavigationService navigationService) : base(navigationService)
        {
            _homeworksService = homeworksService;

            AccountViewModel = accountViewModel.DisposeWith(Disposables);

            GetHomeworkEntries = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            {
                var currentPeriod = accountContext.Account.Periods.CurrentOrLast();

                return GetEntries(accountContext.Account.Id, currentPeriod.Id, forceSync)
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                    .TakeUntilOtherAccount(accountContext);
            });

            _entries = GetHomeworkEntries.ToProperty(this, vm => vm.Entries);

            ShowHomeworkDetails = ReactiveCommand.Create((AccountEntityId lessonId) =>
            {
                var homework = CurrentWeekEntries?.First(g => g.Id == lessonId);

                navigationService.NavigateAsync(nameof(HomeworkDetailsView),
                    (nameof(HomeworkDetailsViewModel.Homework), homework));

                return Unit.Default;
            });

            AddHomework = ReactiveCommand.CreateFromTask(async () =>
            {
                await navigationService.NavigateAsync(nameof(CustomEntryView), new NavigationParameters
                {
                    { nameof(CustomEntryKind), CustomEntryKind.Homework },
                    { nameof(CustomEntryViewModel.Deadline), SelectedDay },
                    { KnownNavigationParameters.UseModalNavigation, true }
                });
            });

            ToggleCompleted = ReactiveCommand.CreateFromTask((Homework homework) =>
                homeworksService.SetCompletedAsync(homework, !homework.IsCompleted));

            MessageBus.Current.Listen<HomeworkCompletionChangedEvent>()
                .Subscribe(e => UpdateCompletion(e.Homework))
                .DisposeWith(Disposables);

            MessageBus.Current.Listen<CustomEntriesChangedEvent>()
                .Select(_ => false)
                .InvokeCommandWhenReady(GetHomeworkEntries)
                .DisposeWith(Disposables);

            var lastDate = SelectedDay;

            this.WhenAnyValue(vm => vm.SelectedDay)
                .Skip(1)
                .Subscribe((d) =>
                {
                    if (Entries == null || lastDate.Month != d.Month)
                    {
                        GetHomeworkEntries.Execute(false).SubscribeAndIgnoreErrors();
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

                    CurrentWeekEntries = Array.AsReadOnly(entries
                        .Where(e => e.Deadline.Date >= monday && e.Deadline.Date <= sunday)
                        .ToArray());
                });

            accountContext.WhenAnyValue(ctx => ctx.Account)
                .WhereNotNull()
                .Select(_ => false)
                .InvokeCommandWhenReady(GetHomeworkEntries)
                .DisposeWith(Disposables);

            currentDay.WhenPassed(() => SelectedDay)
                .Subscribe(day => SelectedDay = day)
                .DisposeWith(Disposables);
        }

        private void UpdateCompletion(Homework changed)
        {
            var key = changed.GetCompletionKey();

            foreach (var homework in Entries ?? [])
            {
                if (homework.Id.AccountId == changed.Id.AccountId && homework.GetCompletionKey() == key)
                {
                    homework.IsCompleted = changed.IsCompleted;
                }
            }
        }

        private IObservable<IReadOnlyCollection<Homework>> GetEntries(int accountId, int periodId,
            bool forceSync = false)
        {
            return _homeworksService.GetHomework(accountId, periodId, forceSync)
                .Select(e => Array.AsReadOnly(e.ToArray()));
        }
    }
}