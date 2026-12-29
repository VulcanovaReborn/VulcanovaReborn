using System.Collections.Generic;
using System.Reactive;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Shared;
using System.Linq;

namespace Vulcanova.Features.Attendance.Justification;

public partial class JustifyAbsenceViewModel : ViewModelBase, IInitialize
{
    public ReactiveCommand<Unit, Unit> SubmitJustification { get; }

    [Reactive]
    public partial string Message { get; set; } = string.Empty;
    
    [Reactive]
    public partial IEnumerable<Lesson> Lessons { get; private set; }

    public bool ExcusesWholeDays { get; }

    public JustifyAbsenceViewModel(
        INavigationService navigationService,
        LessonsService lessonsService,
        AccountContext accountContext) : base(navigationService)
    {
        ExcusesWholeDays = lessonsService.ExcusesWholeDays(accountContext.Account);

        SubmitJustification = ReactiveCommand.CreateFromTask( async () =>
        {
            await lessonsService.SubmitAbsenceJustificationAsync(accountContext.Account.Id, Lessons.ToArray(), Message);

            await navigationService.GoBackAsync(("didJustify", true));
        });
    }

    public void Initialize(INavigationParameters parameters)
    {
        Lessons = (IEnumerable<Lesson>) parameters[nameof(Lessons)];
    }
}