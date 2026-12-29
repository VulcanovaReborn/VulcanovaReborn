using System.Reactive;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.CustomEntries;
using Vulcanova.Resources;
using Microsoft.Maui.ApplicationModel;

namespace Vulcanova.Features.Homework.HomeworkDetails;

public sealed partial class HomeworkDetailsViewModel : ViewModelBase, IInitialize
{
    [Reactive] public partial Homework Homework { get; private set; }

    public ReactiveCommand<string, Unit> OpenAttachment { get; }
    public ReactiveCommand<Unit, Unit> DeleteHomework { get; }
    public ReactiveCommand<Unit, Unit> ToggleCompleted { get; }

    public HomeworkDetailsViewModel(
        INavigationService navigationService,
        IHomeworkRepository homeworkRepository,
        IHomeworkService homeworkService,
        IPageDialogService dialogService) : base(navigationService)
    {
        OpenAttachment = ReactiveCommand.CreateFromTask(async (string url) =>
        {
            await Browser.OpenAsync(url);

            return Unit.Default;
        });

        ToggleCompleted = ReactiveCommand.CreateFromTask(() =>
            homeworkService.SetCompletedAsync(Homework, !Homework.IsCompleted));

        DeleteHomework = ReactiveCommand.CreateFromTask(async () =>
        {
            if (!await dialogService.DisplayAlertAsync(Strings.CustomEntryDeleteTitle, Homework.Subject.Name,
                    Strings.CommonDelete, Strings.CommonCancel))
            {
                return;
            }

            await homeworkRepository.SetCompletedAsync(Homework, false);
            await homeworkRepository.DeleteCustomHomeworkAsync(Homework.Id);
            await navigationService.GoBackAsync();

            MessageBus.Current.SendMessage(new CustomEntriesChangedEvent());
        });
    }

    public void Initialize(INavigationParameters parameters)
    {
        Homework = parameters.GetValue<Homework>(nameof(Homework));
    }
}