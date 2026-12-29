using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using Prism.Navigation;
using Prism.Services;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Grades.Simulation;
using Vulcanova.Features.Grades.Summary;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared.Sharing;
using Vulcanova.Resources;

namespace Vulcanova.Features.Grades.SubjectDetails;

public sealed partial class GradesSubjectDetailsViewModel : ReactiveObject, IInitialize
{
    [Reactive]
    public partial SubjectGrades Subject { get; private set; }

    [Reactive] public partial string Average { get; private set; }
    [Reactive] public partial string AnnualAverage { get; private set; }

    [Reactive] public partial object[] Grades { get; private set; }
    [Reactive] public partial double GradeColumnWidth { get; private set; } = DefaultGradeColumnWidth;

    private const double DefaultGradeColumnWidth = 46;
    private const double WidestGradeColumnWidth = 100;
    private const double GradeCharacterWidth = 12;

    private readonly ObservableCollection<SimulatedGrade> _simulatedGrades = [];
    private readonly AppSettings _appSettings;
    
    private readonly ObservableAsPropertyHelper<bool> _canShare;
    public bool CanShare => _canShare?.Value ?? false;

    public ReactiveCommand<Grade, Unit> ShareGrade { get; }
    
    public ReactiveCommand<Unit, Unit> ShowAnnualAverageRemarks { get; }

    public ReactiveCommand<Unit, Unit> OpenSimulation { get; }

    public ReactiveCommand<SimulatedGrade, Unit> RemoveSimulatedGrade { get; }

    public GradesSubjectDetailsViewModel(
        AppSettings appSettings,
        IPageDialogService dialogService,
        ImageSharer imageSharer,
        INavigationService navigationService)
    {
        _appSettings = appSettings;

        var canShare = appSettings.WhenAnyValue(settings => settings.LongPressToShareGrade);

        ShareGrade = ReactiveCommand.CreateFromTask(async (Grade grade) =>
        {
            if (string.IsNullOrEmpty(grade.ContentRaw)) return;

            await imageSharer.ShareAsync(new ShareCard
            {
                Highlight = grade.ContentRaw,
                Title = grade.Column.Subject.Name,
                Details = [grade.DateCreated?.ToShortDateString(), grade.Column.Name]
            });
        }, canShare);

        _canShare = canShare.ToProperty(this, vm => vm.CanShare);

        ShowAnnualAverageRemarks = ReactiveCommand.CreateFromTask(async _ =>
            await dialogService.DisplayAlertAsync(Strings.AnnualAverageRemarksDialogTitle,
                Strings.AnnualAverageRemarksDialogMessage, "OK"));

        OpenSimulation = ReactiveCommand.CreateFromTask(async _ =>
        {
            await navigationService.NavigateAsync(nameof(GradeSimulationView),
                ("SimulatedGrades", _simulatedGrades),
                (nameof(GradeSimulationViewModel.UsesPoints), UsesPoints()));
        });

        RemoveSimulatedGrade = ReactiveCommand.Create((SimulatedGrade grade) =>
        {
            _simulatedGrades.Remove(grade);
        });

        _simulatedGrades.CollectionChanged += (_, _) => ShowGrades();
    }

    public void Initialize(INavigationParameters parameters)
    {
        Subject = (SubjectGrades) parameters[nameof(Subject)];
        ShowGrades();
    }

    private bool UsesPoints() =>
        Subject.Grades.UsePoints(_appSettings.Modifiers)
        || Subject.Average == null && Subject.AnnualGrades.UsePoints(_appSettings.Modifiers);

    private void ShowGrades()
    {
        var longestGradeLength = Subject.Grades.Select(g => g.Content)
            .Concat(_simulatedGrades.Select(g => g.Content))
            .Max(content => content?.Length ?? 0);

        GradeColumnWidth = longestGradeLength <= 3
            ? DefaultGradeColumnWidth
            : Math.Min(longestGradeLength * GradeCharacterWidth + 8, WidestGradeColumnWidth);

        Grades = [.. _simulatedGrades.Reverse(), .. Subject.Grades];

        Average = FormatChange(Subject.Average,
            Subject.Grades.AverageWithSimulated(Subject.Average, _simulatedGrades, _appSettings.Modifiers));
        AnnualAverage = FormatChange(Subject.AnnualAverage,
            Subject.AnnualGrades.AverageWithSimulated(Subject.AnnualAverage, _simulatedGrades, _appSettings.Modifiers));

        string FormatChange(GradeAverage? current, GradeAverage? simulated) =>
            _simulatedGrades.Count == 0 || current == null || current == simulated
                ? $"{simulated}"
                : $"{current} → {simulated}";
    }
}
