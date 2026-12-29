using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;
using Vulcanova.Features.Shared.Sharing;
using Vulcanova.Resources;

namespace Vulcanova.Features.Grades.Final;

public partial class FinalGradesViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IEnumerable<FinalGradesEntry>> GetFinalGrades { get; }

    private readonly ObservableAsPropertyHelper<IEnumerable<FinalGradesEntry>> _finalGrades;
    private IEnumerable<FinalGradesEntry> FinalGrades => _finalGrades?.Value;

    [Reactive] public partial int? PeriodId { get; set; }
    [Reactive] private partial IReadOnlyCollection<FinalGradesEntry> VisibleGrades { get; set; }
    [Reactive] private partial FinalAverages FinalAverages { get; set; }

    public ReactiveCommand<FinalGradesEntry, Unit> ShareGrade { get; }

    private readonly ObservableAsPropertyHelper<bool> _canShare;
    public bool CanShare => _canShare?.Value ?? false;

    private readonly ObservableAsPropertyHelper<IEnumerable<object>> _finalGradeItems;
    public IEnumerable<object> FinalGradeItems => _finalGradeItems?.Value;

    public FinalGradesViewModel(
        INavigationService navigationService,
        IFinalGradesService finalGradesService,
        AccountContext accountContext,
        AppSettings settings,
        ImageSharer imageSharer) : base(navigationService)
    {
        GetFinalGrades = ReactiveCommand.CreateFromObservable((bool forceSync) =>
                finalGradesService
                    .GetPeriodGrades(accountContext.Account.Id, PeriodId!.Value, forceSync)
                    .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                    .TakeUntil(this.WhenAnyValue(vm => vm.PeriodId).Skip(1)),
            this.WhenAnyValue(vm => vm.PeriodId)
                .Select(v => v != null));

        _finalGrades = GetFinalGrades.ToProperty(this, vm => vm.FinalGrades);

        this.WhenAnyValue(vm => vm.PeriodId)
            .WhereNotNull()
            .Subscribe(v => GetFinalGrades.Execute().SubscribeAndIgnoreErrors());

        var modifiersObservable = settings
            .WhenAnyValue(s => s.Modifiers.PlusSettings.SelectedValue, s => s.Modifiers.MinusSettings.SelectedValue,
                s => s.HideFailingGrades)
            .WhereNotNull();

        this.WhenAnyValue(vm => vm.FinalGrades)
            .WhereNotNull()
            .CombineLatest(modifiersObservable)
            .Subscribe(values =>
            {
                var grades = (settings.HideFailingGrades ? values.First.WithoutFailing() : values.First).ToArray();

                FinalAverages = grades.Averages(settings.Modifiers);
                VisibleGrades = grades;
            })
            .DisposeWith(Disposables);
        
        _finalGradeItems = this.WhenAnyValue(vm => vm.VisibleGrades)
            .WhereNotNull()
            .Select(grades => FinalAverages is { HasFinal: true } or { HasPredicted: true }
                ? grades.Cast<object>().Prepend(FinalAverages)
                : grades)
            .ToProperty(this, vm => vm.FinalGradeItems);

        var canShare = settings.WhenAnyValue(s => s.LongPressToShareGrade);

        ShareGrade = ReactiveCommand.CreateFromTask(async (FinalGradesEntry entry) =>
        {
            if (string.IsNullOrEmpty(entry.FinalGrade) && string.IsNullOrEmpty(entry.PredictedGrade)) return;

            await imageSharer.ShareAsync(CreateShareCard(entry));
        }, canShare);

        _canShare = canShare.ToProperty(this, vm => vm.CanShare).DisposeWith(Disposables);
    }

    private static ShareCard CreateShareCard(FinalGradesEntry entry)
    {
        if (string.IsNullOrEmpty(entry.FinalGrade))
        {
            return new ShareCard
            {
                Highlight = entry.PredictedGrade,
                Title = entry.Subject.Name,
                Details = [Strings.PredictedGradeLabel]
            };
        }

        return new ShareCard
        {
            Highlight = entry.FinalGrade,
            Title = entry.Subject.Name,
            Details =
            [
                Strings.FinalGradeLabel,
                string.IsNullOrEmpty(entry.PredictedGrade) ? null : $"{Strings.PredictedGradeLabel}: {entry.PredictedGrade}"
            ]
        };
    }
}
