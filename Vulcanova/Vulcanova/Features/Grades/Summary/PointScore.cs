using System.Globalization;
using System.Text.RegularExpressions;

namespace Vulcanova.Features.Grades.Summary;

public readonly partial record struct PointScore(decimal Points, decimal MaxPoints)
{
    public static PointScore? Parse(string content)
    {
        var match = ScoreRegex().Match(content ?? string.Empty);

        if (!match.Success)
        {
            return null;
        }

        var maxPoints = match.Groups["max"].Success ? ParseNumber(match.Groups["max"].Value) : 100;

        return maxPoints > 0 ? new PointScore(ParseNumber(match.Groups["points"].Value), maxPoints) : null;
    }

    private static decimal ParseNumber(string number) =>
        decimal.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\s*(?<points>[0-9]{1,6}(?:[.,][0-9]{1,6})?)\s*(?:%|/\s*(?<max>[0-9]{1,6}(?:[.,][0-9]{1,6})?))\s*$")]
    private static partial Regex ScoreRegex();
}
