using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Shared;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Grades.SubjectDetails;
using Vulcanova.Features.Settings;
using Vulcanova.Uonet.Api.Auth;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Unit = System.Reactive.Unit;

namespace Vulcanova.Features.Grades.Summary;

public partial class GradesSummaryViewModel : ViewModelBase
{
    public ReactiveCommand<bool, GradesResult> GetGrades { get; }

    public ReactiveCommand<int, Unit> ShowSubjectGradesDetails { get; }

    [Reactive] private partial IEnumerable<SubjectGrades> Grades { get; set; }

    [Reactive] public partial int? PeriodId { get; set; }

    [Reactive] public partial SubjectGrades CurrentSubject { get; private set; }

    private readonly ObservableAsPropertyHelper<GradesResult> _rawGrades;
    private GradesResult RawGrades => _rawGrades?.Value;
    [Reactive] public partial GradeAverage? PartialGradesAverage { get; private set; }

    private IObservable<ModifiersSettings> ModifiersSettings { get; }
    
    private readonly ObservableAsPropertyHelper<IEnumerable<object>> _gradeItems;
    public IEnumerable<object> GradeItems => _gradeItems?.Value;

    public GradesSummaryViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        IGradesService gradesService,
        IAverageGradesService averageGradesService,
        AppSettings settings) : base(navigationService)
    {
        GetGrades = ReactiveCommand.CreateFromObservable((bool forceSync) =>
        {
            var grades = gradesService
                .GetSameLevelPeriodsGrades(accountContext.Account, PeriodId!.Value, forceSync);

            var averageGrades =
                accountContext.Account.Capabilities.Contains(AccountCapabilities.GradesAverageEnabled)
                    ? averageGradesService
                        .GetAverageGrades(accountContext.Account.Id, PeriodId!.Value, forceSync)
                    : Observable.Return(Array.Empty<AverageGrade>());

            return grades.CombineLatest(averageGrades)
                .Select(x => new GradesResult(x.First, x.Second))
                .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                .TakeUntil(this.WhenAnyValue(vm => vm.PeriodId).Skip(1));
        }, this.WhenAnyValue(vm => vm.PeriodId)
            .Select(v => v != null));

        _rawGrades = GetGrades.ToProperty(this, vm => vm.RawGrades);

        ShowSubjectGradesDetails = ReactiveCommand.Create((int subjectId) =>
        {
            CurrentSubject = Grades?.First(g => g.SubjectId == subjectId);

            if (Microsoft.Maui.Devices.DeviceInfo.Platform == Microsoft.Maui.Devices.DevicePlatform.iOS)
            {
                navigationService.NavigateAsync(nameof(GradesSubjectDetailsView), 
                    ("Subject", CurrentSubject));
            }

            return Unit.Default;
        });

        this.WhenAnyValue(vm => vm.PeriodId)
            .WhereNotNull()
            .Subscribe(v =>
            {
                GetGrades.Execute(false).SubscribeAndIgnoreErrors();
            });

        var modifiersObservable = settings
            .WhenAnyValue(s => s.Modifiers.PlusSettings.SelectedValue, s => s.Modifiers.MinusSettings.SelectedValue,
                s => s.ForceAverageCalculationByApp, s => s.HideFailingGrades)
            .WhereNotNull();

        this.WhenAnyValue(vm => vm.RawGrades)
            .WhereNotNull()
            .CombineLatest(modifiersObservable)
            .Subscribe(values =>
            {
                var (grades, _) = values;
                var visibleGrades = GetVisibleGrades(grades, settings).ToArray();

                PartialGradesAverage = visibleGrades
                    .Where(g => g.PeriodId == PeriodId!.Value)
                    .SelectMany(g => g.Grades)
                    .Average(settings.Modifiers);
                Grades = ToSubjectGrades(PeriodId!.Value, visibleGrades, grades.AverageGrades, settings);
            })
            .DisposeWith(Disposables);

        _gradeItems = this.WhenAnyValue(vm => vm.Grades)
            .WhereNotNull()
            .Select(grades => PartialGradesAverage is { } average ? grades.Cast<object>().Prepend(average) : grades)
            .ToProperty(this, vm => vm.GradeItems);
    }

    private static IEnumerable<PeriodGrades> GetVisibleGrades(GradesResult result, AppSettings settings) =>
        settings.HideFailingGrades
            ? result.PeriodGrades.Select(p => p with { Grades = p.Grades.WithoutFailing() })
            : result.PeriodGrades;

    private static IEnumerable<SubjectGrades> ToSubjectGrades(int selectedPeriodId,
        IEnumerable<PeriodGrades> periodGrades, IEnumerable<AverageGrade> averageGrades,
        AppSettings settings)
    {
        var averageGradesArray = averageGrades as AverageGrade[] ?? averageGrades.ToArray();

        var groupedGrades = periodGrades
            .SelectMany(x => x.Grades.Select(g => new
            {
                Grade = g,
                x.PeriodId
            }))
            .GroupBy(x => new
            {
                x.Grade.Column.Subject.Id,
                x.Grade.Column.Subject.Name,
            });

        return groupedGrades
            .Select(g =>
            {
                var selectedPeriodGrades = g
                    .Where(x => x.PeriodId == selectedPeriodId)
                    .Select(x => x.Grade)
                    .ToArray();

                var annualGrades = g.Select(x => x.Grade).ToArray();

                return new SubjectGrades
                {
                    SubjectId = g.Key.Id,
                    SubjectName = g.Key.Name,
                    Average = CalculatePartialGradesAverage(g.Key.Id, selectedPeriodGrades, averageGradesArray, settings),
                    AnnualAverage = annualGrades.Average(settings.Modifiers),
                    AnnualGrades = annualGrades,
                    Grades = new ObservableCollection<Grade>(selectedPeriodGrades)
                };
            })
            .Where(x => x.Grades.Count > 0)
            .ToArray();
    }

    private static GradeAverage? CalculatePartialGradesAverage(int subjectId, IReadOnlyCollection<Grade> grades,
        IEnumerable<AverageGrade> averageGrades, AppSettings settings)
    {
        if (settings.ForceAverageCalculationByApp || settings.HideFailingGrades || grades.UsePoints(settings.Modifiers))
        {
            return grades.Average(settings.Modifiers);
        }

        return averageGrades.SingleOrDefault(x => x.SubjectId == subjectId) is { } registerAverage
            ? new GradeAverage(registerAverage.Average)
            : grades.Average(settings.Modifiers);
    }

    public sealed record GradesResult(IEnumerable<PeriodGrades> PeriodGrades, IEnumerable<AverageGrade> AverageGrades);
}
