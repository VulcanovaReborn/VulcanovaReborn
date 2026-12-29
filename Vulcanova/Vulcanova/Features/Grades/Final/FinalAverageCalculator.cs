using System.Collections.Generic;
using System.Linq;
using Vulcanova.Features.Grades.Summary;
using Vulcanova.Features.Settings;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Grades.Final;

public record FinalAverages(decimal? Final, decimal? Predicted)
{
    public bool HasFinal => Final != null;
    public bool HasPredicted => Predicted != null;
}

public static class FinalAverageCalculator
{
    public static FinalAverages Averages(this IEnumerable<FinalGradesEntry> entries, ModifiersSettings modifiers)
    {
        var subjects = entries.Where(e => e.Subject.Id != Subject.BehaviourSubjectId).ToArray();

        return new FinalAverages(
            Average(subjects.Select(e => e.FinalGrade), modifiers),
            Average(subjects.Select(e => e.PredictedGrade), modifiers));
    }

    private static decimal? Average(IEnumerable<string> grades, ModifiersSettings modifiers)
    {
        bool TryGetValueFromDescriptiveForm(string s, out decimal value) =>
            (value = s.Trim().ToLowerInvariant() switch
            {
                "cel" or "celujący" => 6,
                "bdb" or "bardzo dobry" => 5,
                "db" or "dobry" => 4,
                "dst" or "dostateczny" => 3,
                "dop" or "dopuszczający" => 2,
                "ndst" or "niedostateczny" => 1,
                _ => 0
            }) != 0;

        var calculableEntries = grades
            .Where(e => !string.IsNullOrEmpty(e))
            .ToArray();

        var values = new List<decimal>(calculableEntries.Length);

        foreach (var entry in calculableEntries)
        {
            if (AverageCalculator.TryGetValueFromContentRaw(entry, modifiers, out var value))
            {
                values.Add(value);
            }
            else if (TryGetValueFromDescriptiveForm(entry, out value))
            {
                values.Add(value);
            }
        }

        if (!values.Any()) return null;

        return values.Sum() / values.Count;
    }
}