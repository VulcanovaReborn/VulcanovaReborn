using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Grades.Summary;

public sealed class GradesSummaryTemplateSelector : DataTemplateSelector
{
    public DataTemplate Average { get; set; }
    public DataTemplate Entry { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        return item is GradeAverage ? Average : Entry;
    }
}