using Microsoft.Maui.Controls;
using Vulcanova.Features.Grades.Simulation;

namespace Vulcanova.Features.Grades.SubjectDetails;

public sealed class SubjectGradeTemplateSelector : DataTemplateSelector
{
    public DataTemplate Received { get; set; }
    public DataTemplate Simulated { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        return item is SimulatedGrade ? Simulated : Received;
    }
}
