using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Exams;
using Vulcanova.Features.Homework;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Timetable;
using Vulcanova.Resources;
using HomeworkSubject = Vulcanova.Uonet.Api.Common.Models.Subject;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Features.CustomEntries;

public partial class CustomEntryViewModel : ViewModelBase, IInitializeAsync
{
    private const int SubjectsSearchDays = 14;

    private readonly AccountContext _accountContext;
    private readonly IExamsRepository _examsRepository;
    private readonly IHomeworkRepository _homeworkRepository;
    private readonly ITimetableEntryRepository _timetableRepository;

    public IReadOnlyList<string> KindNames { get; } =
        [Strings.CustomEntryExam, Strings.CustomEntryQuiz, Strings.CustomEntryHomework];

    [Reactive] public partial int SelectedKind { get; set; }
    [Reactive] public partial string SubjectName { get; set; }
    [Reactive] public partial DateTime Deadline { get; set; } = DateTime.Today.AddDays(1);
    [Reactive] public partial string Content { get; set; }
    [Reactive] public partial IReadOnlyCollection<string> KnownSubjects { get; private set; } = [];

    public ReactiveCommand<string, Unit> SelectSubject { get; }
    public ReactiveCommand<Unit, Unit> Save { get; }

    public CustomEntryViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        IExamsRepository examsRepository,
        IHomeworkRepository homeworkRepository,
        ITimetableEntryRepository timetableRepository) : base(navigationService)
    {
        _accountContext = accountContext;
        _examsRepository = examsRepository;
        _homeworkRepository = homeworkRepository;
        _timetableRepository = timetableRepository;

        SelectSubject = ReactiveCommand.Create((string name) => { SubjectName = name; });

        Save = ReactiveCommand.CreateFromTask(async () =>
        {
            await SaveAsync(_accountContext.Account);

            MessageBus.Current.SendMessage(new CustomEntriesChangedEvent());

            await navigationService.GoBackAsync();
        }, this.WhenAnyValue(vm => vm.SubjectName, name => !string.IsNullOrWhiteSpace(name)));
    }

    public async Task InitializeAsync(INavigationParameters parameters)
    {
        if (parameters.TryGetValue<CustomEntryKind>(nameof(CustomEntryKind), out var kind))
        {
            SelectedKind = (int)kind;
        }

        if (parameters.TryGetValue<DateTime>(nameof(Deadline), out var day) && day.Date > DateTime.Today)
        {
            Deadline = day.Date;
        }

        var account = _accountContext.Account;
        var entries = await _timetableRepository.GetEntriesForPupilAsync(account.Id, account.Pupil.Id,
            DateTime.Today.AddDays(-SubjectsSearchDays), DateTime.Today.AddDays(SubjectsSearchDays));

        KnownSubjects = entries
            .Select(e => e.Subject?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Order(StringComparer.CurrentCulture)
            .ToArray();
    }

    private Task SaveAsync(Account account)
    {
        var id = CustomEntryId.Create(account.Id);
        var subjectName = SubjectName.Trim();
        var content = Content?.Trim() ?? string.Empty;

        return (CustomEntryKind)SelectedKind switch
        {
            CustomEntryKind.Homework => _homeworkRepository.AddCustomHomeworkAsync(new Homework.Homework
            {
                Id = id,
                PupilId = account.Pupil.Id,
                Subject = new HomeworkSubject { Name = subjectName },
                Content = content,
                DateCreated = DateTime.Now,
                Deadline = Deadline.Date,
                Attachments = [],
                IsCustom = true
            }),
            _ => _examsRepository.AddCustomExamAsync(new Exam
            {
                Id = id,
                PupilId = account.Pupil.Id,
                Type = KindNames[SelectedKind],
                Subject = new Subject { Name = subjectName },
                Content = content,
                DateCreated = DateTime.Now,
                DateModify = DateTime.Now,
                Deadline = Deadline.Date,
                IsCustom = true
            })
        };
    }
}
