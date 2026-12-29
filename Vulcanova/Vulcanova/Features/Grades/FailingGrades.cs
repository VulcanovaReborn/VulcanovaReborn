using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Vulcanova.Features.Grades.Final;

namespace Vulcanova.Features.Grades;

public static partial class FailingGrades
{
    public static IEnumerable<Grade> WithoutFailing(this IEnumerable<Grade> grades) =>
        grades.Where(g => !IsFailing(g.ContentRaw) && !IsFailing(g.Content));

    public static IEnumerable<FinalGradesEntry> WithoutFailing(this IEnumerable<FinalGradesEntry> entries) =>
        entries.Select(e => new FinalGradesEntry
        {
            Id = e.Id,
            PupilId = e.PupilId,
            PeriodId = e.PeriodId,
            Subject = e.Subject,
            PredictedGrade = IsFailing(e.PredictedGrade) ? null : e.PredictedGrade,
            FinalGrade = IsFailing(e.FinalGrade) ? null : e.FinalGrade,
            Entry3 = e.Entry3,
            DateModify = e.DateModify
        });

    private static bool IsFailing(string grade) => grade != null && FailingGradeRegex().IsMatch(grade);

    [GeneratedRegex(@"^\s*1(?:[.,]0+)?\s*[+\-−=]*\s*$|^\s*ndst\b|niedostateczn", RegexOptions.IgnoreCase)]
    private static partial Regex FailingGradeRegex();
}
