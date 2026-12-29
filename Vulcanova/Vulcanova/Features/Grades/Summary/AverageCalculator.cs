using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Vulcanova.Features.Grades.Simulation;
using Vulcanova.Features.Settings;

namespace Vulcanova.Features.Grades.Summary;

public static class AverageCalculator
{
    public static GradeAverage? Average(this IEnumerable<Grade> grades, ModifiersSettings modifiers)
    {
        var gradesArray = grades.ToArray();
        var weightedGrades = gradesArray.WithWeights(modifiers);

        if (weightedGrades.Count > 0)
        {
            return new GradeAverage(
                weightedGrades.Sum(g => g.Value * g.Weight) / weightedGrades.Sum(g => g.Weight));
        }

        return gradesArray.UsePoints(modifiers) ? PercentageAverage(gradesArray, []) : null;
    }

    public static bool UsePoints(this IReadOnlyCollection<Grade> grades, ModifiersSettings modifiers) =>
        grades.Any(g => PointScore.Parse(g.ContentRaw) != null)
        && !grades.Any(g => GetNumericValue(g, modifiers) != null);

    public static GradeAverage? AverageWithSimulated(this IReadOnlyCollection<Grade> grades, GradeAverage? average,
        IReadOnlyCollection<SimulatedGrade> simulatedGrades, ModifiersSettings modifiers)
    {
        if (average is { IsPercentage: true } || average == null && simulatedGrades.Any(g => g.Score != null))
        {
            return PercentageAverage(grades, simulatedGrades);
        }

        var numericSimulatedGrades = simulatedGrades.Where(g => g.Score == null).ToArray();

        if (numericSimulatedGrades.Length == 0)
        {
            return average;
        }

        var gradesWeight = average == null ? 0 : grades.WithWeights(modifiers).Sum(g => g.Weight);
        if (average != null && gradesWeight == 0)
        {
            gradesWeight = Math.Max(1, grades.Count(g => GetNumericValue(g, modifiers) != null));
        }

        return new GradeAverage(
            ((average?.Value ?? 0) * gradesWeight + numericSimulatedGrades.Sum(g => g.Value * g.Weight))
            / (gradesWeight + numericSimulatedGrades.Sum(g => g.Weight)));
    }

    private static GradeAverage? PercentageAverage(IEnumerable<Grade> grades, IEnumerable<SimulatedGrade> simulatedGrades)
    {
        var scores = grades
            .Select(g => (Score: PointScore.Parse(g.ContentRaw), g.Column.Weight))
            .Where(g => g.Score != null)
            .Select(g => (Score: g.Score!.Value, g.Weight))
            .ToArray();

        // Registers usually leave point grades without a weight.
        if (scores.All(g => g.Weight <= 0))
        {
            scores = scores.Select(g => (g.Score, 1m)).ToArray();
        }

        var weightedScores = scores
            .Where(g => g.Weight > 0)
            .Concat(simulatedGrades.Where(g => g.Score != null).Select(g => (Score: g.Score!.Value, g.Weight)))
            .ToArray();

        return weightedScores.Length == 0
            ? null
            : new GradeAverage(100 * weightedScores.Sum(g => g.Score.Points * g.Weight)
                               / weightedScores.Sum(g => g.Score.MaxPoints * g.Weight), IsPercentage: true);
    }

    private static List<(decimal Value, decimal Weight)> WithWeights(this IEnumerable<Grade> grades,
        ModifiersSettings modifiers) =>
        grades
            .Select(g => (Value: GetNumericValue(g, modifiers), g.Column.Weight))
            .Where(g => g.Value != null && g.Weight > 0)
            .Select(g => (g.Value!.Value, g.Weight))
            .ToList();

    private static decimal? GetNumericValue(Grade grade, ModifiersSettings modifiers) =>
        grade.Value == null || PointScore.Parse(grade.ContentRaw) != null
            ? null
            : TryGetValueFromContentRaw(grade.ContentRaw, modifiers);

    private static readonly Regex ValueRegex = new("(\\d+(?:[.,]\\d+)?)([+|-])?");

    public static bool TryGetValueFromContentRaw(string contentRaw, ModifiersSettings modifiers, out decimal d)
    {
        var value = TryGetValueFromContentRaw(contentRaw, modifiers);

        if (value == null)
        {
            d = 0;
            return false;
        }
            
        d = value.Value;
        return true;
    }

    private static decimal? TryGetValueFromContentRaw(string contentRaw, ModifiersSettings modifiers)
    {
        var match = ValueRegex.Match(contentRaw);

        if (!match.Success)
        {
            return null;
        }

        if (!decimal.TryParse(match.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture, out var numericValue))
        {
            return null;
        }

        if (!match.Groups[2].Success)
        {
            return numericValue;
        }

        var modifier = GradeModifier.FromString(match.Groups[2].Value, modifiers);
        return modifier.ApplyTo(numericValue);
    }
}