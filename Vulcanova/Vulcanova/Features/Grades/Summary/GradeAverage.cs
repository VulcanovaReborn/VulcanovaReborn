namespace Vulcanova.Features.Grades.Summary;

public readonly record struct GradeAverage(decimal Value, bool IsPercentage = false)
{
    public override string ToString() => IsPercentage ? $"{Value:0.##}%" : $"{Value:F2}";
}
