using System.Globalization;
using System.Text.RegularExpressions;
using Vulcanova.Features.Grades.Summary;
using Vulcanova.Features.Settings;

namespace Vulcanova.Features.Grades.Simulation;

public sealed partial class SimulatedGrade
{
    public string Content { get; }
    public decimal Value { get; }
    public PointScore? Score { get; }
    public decimal Weight { get; }

    private SimulatedGrade(string content, decimal value, PointScore? score, decimal weight)
    {
        Content = content;
        Value = value;
        Score = score;
        Weight = weight;
    }

    public static bool TryCreate(string content, string weight, bool usesPoints, ModifiersSettings modifiers,
        out SimulatedGrade grade)
    {
        grade = null;

        var trimmedContent = content?.Trim() ?? string.Empty;
        var trimmedWeight = weight?.Trim() ?? string.Empty;

        if (!WeightRegex().IsMatch(trimmedWeight))
        {
            return false;
        }

        var score = usesPoints ? PointScore.Parse(trimmedContent) : null;
        var value = score?.Points ?? 0;

        if (usesPoints
                ? score == null
                : !ContentRegex().IsMatch(trimmedContent)
                  || !AverageCalculator.TryGetValueFromContentRaw(trimmedContent, modifiers, out value))
        {
            return false;
        }

        var parsedWeight = decimal.Parse(trimmedWeight.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (parsedWeight == 0)
        {
            return false;
        }

        grade = new SimulatedGrade(trimmedContent, value, score, parsedWeight);
        return true;
    }

    [GeneratedRegex(@"^[0-9]{1,3}(?:[.,][0-9]{1,2})?[+-]?$")]
    private static partial Regex ContentRegex();

    [GeneratedRegex(@"^[0-9]{1,3}(?:[.,][0-9]{1,2})?$")]
    private static partial Regex WeightRegex();
}
