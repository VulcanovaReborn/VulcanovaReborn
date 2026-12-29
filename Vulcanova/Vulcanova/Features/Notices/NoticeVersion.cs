using System;
using System.Globalization;
using System.Linq;

namespace Vulcanova.Features.Notices;

public static class NoticeVersion
{
    private const int PartCount = 4;

    public static bool Contains(this NoticeVersionRange range, string version) =>
        range == null
        || (string.IsNullOrEmpty(range.From) || Compare(version, range.From, PartCount) >= 0)
        && (string.IsNullOrEmpty(range.To) || Compare(version, range.To, range.To.Split('.').Length) <= 0);

    private static int Compare(string first, string second, int partCount) =>
        Parse(first).Zip(Parse(second), (a, b) => a.CompareTo(b)).Take(partCount).FirstOrDefault(x => x != 0);

    private static int[] Parse(string version) =>
        version.Split('.')
            .Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var part) ? part : 0)
            .Concat(Enumerable.Repeat(0, PartCount))
            .Take(PartCount)
            .ToArray();
}
