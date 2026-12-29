using System.Collections.Generic;
using System.Reactive;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Settings;
using Vulcanova.Resources;

namespace Vulcanova.Features.Grades.Simulation;

public sealed partial class GradeSimulationViewModel : ReactiveObject, IInitialize
{
    [Reactive] public partial string SimulatedContent { get; set; }
    [Reactive] public partial string SimulatedWeight { get; set; } = "1";

    [Reactive] public partial bool UsesPoints { get; private set; }

    public string GradePlaceholder => UsesPoints ? Strings.GradeSimulationPointsLabel : Strings.GradeSimulationGradeLabel;

    public ReactiveCommand<Unit, Unit> AddSimulatedGrade { get; }

    private ICollection<SimulatedGrade> _simulatedGrades;

    public GradeSimulationViewModel(AppSettings appSettings, INavigationService navigationService)
    {
        AddSimulatedGrade = ReactiveCommand.CreateFromTask(async _ =>
        {
            if (!SimulatedGrade.TryCreate(SimulatedContent, SimulatedWeight, UsesPoints, appSettings.Modifiers, out var grade))
            {
                return;
            }

            _simulatedGrades.Add(grade);
            await navigationService.GoBackAsync();
        }, this.WhenAnyValue(vm => vm.SimulatedContent, vm => vm.SimulatedWeight, vm => vm.UsesPoints,
            (content, weight, usesPoints) => SimulatedGrade.TryCreate(content, weight, usesPoints, appSettings.Modifiers, out _)));
    }

    public void Initialize(INavigationParameters parameters)
    {
        _simulatedGrades = (ICollection<SimulatedGrade>) parameters["SimulatedGrades"];
        UsesPoints = (bool) parameters[nameof(UsesPoints)];
        this.RaisePropertyChanged(nameof(GradePlaceholder));
    }
}
