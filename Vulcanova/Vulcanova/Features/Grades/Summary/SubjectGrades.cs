using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Vulcanova.Features.Grades.Summary;

public class SubjectGrades
{
    public int SubjectId { get; set; }
    public string SubjectName { get; set; }
    public GradeAverage? Average { get; set; }
    public GradeAverage? AnnualAverage { get; set; }
    public IReadOnlyCollection<Grade> AnnualGrades { get; set; }
    public ObservableCollection<Grade> Grades { get; set; }
}