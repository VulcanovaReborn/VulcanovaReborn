using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Extensions;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Features.Exams;
using Vulcanova.Features.Grades;
using Vulcanova.Features.Homework;
using Vulcanova.Features.LuckyNumber;
using Vulcanova.Features.Messages;
using Vulcanova.Features.Notices;
using Vulcanova.Features.Notices.NoticeDetails;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Timetable;
using Vulcanova.Uonet.Api.MessageBox;

namespace Vulcanova.Features.Dashboard
{
    public partial class DashboardViewModel : ViewModelBase
    {
        public ReactiveCommand<bool, DashboardModel> RefreshData { get; }
        public ReactiveCommand<bool, int?> LoadUnreadMessagesCount { get; }
        public ReactiveCommand<string, INavigationResult> OpenTab { get; }
        public ReactiveCommand<string, INavigationResult> OpenPage { get; }
        public ReactiveCommand<Notice, System.Reactive.Unit> OpenNotice { get; }
        public ReactiveCommand<Notice, System.Reactive.Unit> DismissNotice { get; }

        public NoticesService Notices { get; }

        private readonly ObservableAsPropertyHelper<DashboardModel> _dashboardModel;
        public DashboardModel DashboardModel => _dashboardModel?.Value;

        private readonly ObservableAsPropertyHelper<int?> _unreadMessagesCount;
        public int? UnreadMessagesCount => _unreadMessagesCount?.Value;

        private readonly ObservableAsPropertyHelper<bool> _isLuckyNumberVisible;
        public bool IsLuckyNumberVisible => _isLuckyNumberVisible?.Value ?? false;

        private readonly ObservableAsPropertyHelper<bool> _isPupilLucky;
        public bool IsPupilLucky => _isPupilLucky?.Value ?? false;

        [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; set; }
        [Reactive] public partial DateTime SelectedDay { get; private set; }

        private readonly ILuckyNumberService _luckyNumberService;
        private readonly ITimetableProvider _timetableProvider;
        private readonly IExamsService _examsService;
        private readonly IGradesService _gradesService;
        private readonly IHomeworkService _homeworksService;
        private readonly IMessageBoxesService _messageBoxesService;
        private readonly IMessagesService _messagesService;
        private readonly AppSettings _settings;

        public DashboardViewModel(
            INavigationService navigationService,
            AccountContext accountContext,
            AccountAwarePageTitleViewModel accountViewModel,
            ILuckyNumberService luckyNumberService,
            IExamsService examsService,
            IGradesService gradesService,
            IHomeworkService homeworksService,
            IMessageBoxesService messageBoxesService,
            IMessagesService messagesService,
            ITimetableProvider timetableProvider,
            CurrentDay currentDay,
            NoticesService notices,
            AppSettings settings) : base(navigationService)
        {
            _luckyNumberService = luckyNumberService;
            _examsService = examsService;
            _gradesService = gradesService;
            _homeworksService = homeworksService;
            _messageBoxesService = messageBoxesService;
            _messagesService = messagesService;
            _timetableProvider = timetableProvider;
            _settings = settings;
            Notices = notices;

            AccountViewModel = accountViewModel.DisposeWith(Disposables);

            var accountChanged = accountContext.WhenAnyValue(ctx => ctx.Account)
                .WhereNotNull()
                .DistinctUntilChanged(account => account.Id);

            LoadUnreadMessagesCount = ReactiveCommand.CreateFromObservable((bool forceRefresh) =>
                GetUnreadMessagesCount(accountContext.Account, forceRefresh)
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                    .TakeUntil(accountChanged.Skip(1)));

            _unreadMessagesCount = LoadUnreadMessagesCount
                .Merge(accountChanged.Select(_ => (int?)null))
                .ToProperty(this, vm => vm.UnreadMessagesCount, scheduler: RxSchedulers.MainThreadScheduler)
                .DisposeWith(Disposables);

            accountChanged
                .Subscribe(_ => notices.RefreshAsync())
                .DisposeWith(Disposables);

            accountChanged.Select(_ => false)
                .Merge(MessageBus.Current.Listen<MessageReadEvent>().Select(_ => false))
                .Merge(MessageBus.Current.Listen<MessagesSyncedEvent>()
                    .Where(e => e.Folder == MessageBoxFolder.Received)
                    .Select(_ => false))
                .InvokeCommandWhenReady(LoadUnreadMessagesCount)
                .DisposeWith(Disposables);

            RefreshData = ReactiveCommand.CreateFromObservable((bool forceRefresh) =>
            {
                if (forceRefresh)
                {
                    LoadUnreadMessagesCount.Execute(true).SubscribeAndIgnoreErrors();
                    _ = notices.RefreshAsync(force: true);
                }

                var accountId = accountContext.Account.Id;
                var selectedPeriodId = accountContext.Account.Periods.CurrentOrLast().Id;
                var failures = new FailureCollector();

                var model = failures.KeepLastValue(GetTimetableEntries(accountId, SelectedDay, forceRefresh))
                    .CombineLatest(
                        failures.KeepLastValue(GetExamEntries(accountId, SelectedDay, forceRefresh)),
                        failures.KeepLastValue(GetHomeworkEntries(accountId, selectedPeriodId, SelectedDay, forceRefresh)),
                        failures.KeepLastValue(GetGrades(accountContext.Account, SelectedDay, selectedPeriodId, forceRefresh)),
                        GetLuckyNumber(accountId, SelectedDay))
                    .Select(values => new DashboardModel
                    {
                        Timetable = values.First,
                        Exams = values.Second,
                        Homework = values.Third,
                        Grades = values.Fourth,
                        LuckyNumber = values.Fifth
                    })
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler);

                return failures.FailAfter(model)
                    .TakeUntilOtherAccount(accountContext)
                    .TakeUntil(this.WhenAnyValue(vm => vm.SelectedDay).Skip(1));
            });

            _dashboardModel = RefreshData.ToProperty(this, vm => vm.DashboardModel);

            _isLuckyNumberVisible = accountChanged.Select(_ => System.Reactive.Unit.Default)
                .Merge(RefreshData.Select(_ => System.Reactive.Unit.Default))
                .Select(_ => Observable.FromAsync(() => _luckyNumberService.IsUsedBySchoolAsync(accountContext.Account))
                    .Catch(Observable.Return(false)))
                .Switch()
                .ToProperty(this, vm => vm.IsLuckyNumberVisible, scheduler: RxSchedulers.MainThreadScheduler)
                .DisposeWith(Disposables);

            _isPupilLucky = this.WhenAnyValue(vm => vm.DashboardModel, vm => vm.SelectedDay)
                .CombineLatest(accountContext.WhenAnyValue(ctx => ctx.Account),
                    (values, account) => account != null && values.Item1?.LuckyNumber?.BelongsTo(account, values.Item2) == true)
                .ToProperty(this, vm => vm.IsPupilLucky, scheduler: RxSchedulers.MainThreadScheduler)
                .DisposeWith(Disposables);

            accountContext.WhenAnyValue(ctx => ctx.Account)
                .WhereNotNull()
                .CombineLatest(
                    this.WhenAnyValue(vm => vm.SelectedDay).Where(day => day != default))
                .Select(_ => false)
                .InvokeCommandWhenReady(RefreshData)
                .DisposeWith(Disposables);

            settings.WhenAnyValue(s => s.HideFailingGrades)
                .Skip(1)
                .Select(_ => false)
                .Merge(MessageBus.Current.Listen<CustomEntriesChangedEvent>().Select(_ => false))
                .Merge(MessageBus.Current.Listen<HomeworkCompletionChangedEvent>().Select(_ => false))
                .InvokeCommandWhenReady(RefreshData)
                .DisposeWith(Disposables);

            currentDay.WhenAnyValue(x => x.Date)
                .BindTo(this, vm => vm.SelectedDay)
                .DisposeWith(Disposables);

            OpenTab = ReactiveCommand.CreateFromTask((string name) =>
                NavigationService.SelectTabAsync(name));

            OpenPage = ReactiveCommand.CreateFromTask((string name) =>
                NavigationService.NavigateAsync(name));

            OpenNotice = ReactiveCommand.CreateFromTask<Notice>(OpenNoticeAsync);
            DismissNotice = ReactiveCommand.CreateFromTask<Notice>(notices.DismissAsync);
        }

        private async Task OpenNoticeAsync(Notice notice)
        {
            if (Uri.TryCreate(notice.Link, UriKind.Absolute, out var link) && link.Scheme is ("https" or "http"))
            {
                await Browser.Default.OpenAsync(link, BrowserLaunchMode.External);
            }
            else if (!string.IsNullOrEmpty(notice.Details))
            {
                await NavigationService.NavigateAsync(nameof(NoticeDetailsView), (nameof(NoticeDetailsView.Notice), notice));
            }
        }

        private IObservable<LuckyNumber.LuckyNumber> GetLuckyNumber(int accountId, DateTime date)
        {
            var displayed = DashboardModel?.LuckyNumber is { } number && number.AccountId == accountId && number.Date.Date == date.Date
                ? number
                : null;

            return Observable.FromAsync(() => _luckyNumberService.GetLuckyNumberAsync(accountId, date))
                .Catch(Observable.Empty<LuckyNumber.LuckyNumber>())
                .StartWith(displayed);
        }

        private IObservable<int?> GetUnreadMessagesCount(Account account, bool forceSync)
        {
            var messageBoxes = _messageBoxesService.GetMessageBoxesByAccountId(account, forceSync);

            return (forceSync ? messageBoxes.TakeLast(1) : messageBoxes)
                .Select(boxes => boxes.SelectedOrFirst())
                .Select(box => box == null
                    ? Observable.Return<int?>(null)
                    : _messagesService.GetMessagesByBox(account, box.GlobalKey, MessageBoxFolder.Received, forceSync)
                        .Select(messages => (int?)messages.Count(m => m.DateRead == null)))
                .Switch()
                .Catch(Observable.Empty<int?>());
        }

        private IObservable<IReadOnlyCollection<TimetableListEntry>> GetTimetableEntries(int accountId,
            DateTime date, bool forceSync = false) =>
            _timetableProvider.GetEntries(accountId, date.Date, forceSync)
                .Select(timetable => timetable.GetValueOrDefault(date.Date));

        private IObservable<IReadOnlyCollection<Homework.Homework>> GetHomeworkEntries(int accountId, int periodId,
            DateTime date, bool forceSync = false)
        {
            return _homeworksService.GetHomework(accountId, periodId, forceSync)
                .Select(list => Array.AsReadOnly(list
                    .Where(e => IsInTheNext7DaysFrom(date.Date, e.Deadline.Date))
                    .OrderBy(e => e.Deadline.Date)
                    .ToArray()));
        }

        private IObservable<IReadOnlyCollection<Exam>> GetExamEntries(int accountId, DateTime date,
            bool forceSync = false)
        {
            // load more entries, but try to hit cache
            var (firstDay, lastDay) = date.GetMondayOfFirstWeekAndSundayOfLastWeekOfMonth();

            var lastShownDay = date.Date.AddDays(7);

            return _examsService.GetExamsByDateRange(accountId, firstDay, lastDay > lastShownDay ? lastDay : lastShownDay, forceSync)
                .Select(list => list
                    .Where(e => IsInTheNext7DaysFrom(date.Date, e.Deadline.Date))
                    .OrderBy(e => e.Deadline.Date)
                    .ToList()
                    .AsReadOnly());
        }

        private IObservable<IReadOnlyCollection<Grade>> GetGrades(Account account, DateTime date, int periodId,
            bool forceSync)
        {
            return _gradesService.GetPeriodGrades(account, periodId, forceSync)
                .Select(list => (_settings.HideFailingGrades ? list.WithoutFailing() : list)
                    .Where(e => (date.Date - e.DateModify.Date).TotalDays <= 7)
                    .OrderByDescending(e => e.DateModify.Date)
                    .ToList()
                    .AsReadOnly());
        }

        private static bool IsInTheNext7DaysFrom(DateTime from, DateTime? d2)
        {
            if (d2 == null) return false;

            var start = from.Date;
            var end = from.Date.AddDays(7);

            return d2.Value.Date >= start && d2.Value.Date <= end;
        }
    }
}