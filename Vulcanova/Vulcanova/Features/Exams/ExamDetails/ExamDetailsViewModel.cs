using System.Reactive;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Resources;

namespace Vulcanova.Features.Exams.ExamDetails;

public sealed class ExamDetailsViewModel : ViewModelBase
{
    public ReactiveCommand<Exam, Unit> DeleteExam { get; }

    public ExamDetailsViewModel(
        INavigationService navigationService,
        IExamsRepository examsRepository,
        IPageDialogService dialogService) : base(navigationService)
    {
        DeleteExam = ReactiveCommand.CreateFromTask(async (Exam exam) =>
        {
            if (!await dialogService.DisplayAlertAsync(Strings.CustomEntryDeleteTitle, exam.Subject.Name,
                    Strings.CommonDelete, Strings.CommonCancel))
            {
                return;
            }

            await examsRepository.DeleteCustomExamAsync(exam.Id);
            await navigationService.GoBackAsync();

            MessageBus.Current.SendMessage(new CustomEntriesChangedEvent());
        });
    }
}
