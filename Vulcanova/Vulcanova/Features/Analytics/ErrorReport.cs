using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Analytics;

public sealed record ErrorReport(
    bool IsCrash,
    string Type,
    string Details,
    string Platform,
    string OsVersion,
    string AppVersion,
    Guid? InstallId = null)
{
    private const int MaxTypeLength = 200;
    private const int MaxDetailsLength = 8000;
    private const int MaxNestedExceptions = 5;

    // Messages of exceptions are left out, because they may contain addresses or personal data.
    public static ErrorReport Create(Exception exception, bool isCrash)
    {
        var exceptions = GetNestedExceptions(exception).Take(MaxNestedExceptions).ToArray();
        var details = string.Join('\n', exceptions.Select(x => $"{GetName(x)}\n{new StackTrace(x, fNeedFileInfo: false)}"))
            .ReplaceLineEndings("\n")
            .Replace("\t", "    ")
            .Trim();

        return new ErrorReport(
            isCrash,
            Shorten(GetName(exceptions[0]), MaxTypeLength),
            Shorten(details, MaxDetailsLength),
            DeviceInfo.Platform.ToString().ToLowerInvariant(),
            DeviceInfo.Version.Major.ToString(),
            AppInfo.VersionString);
    }

    public static IEnumerable<Exception> GetNestedExceptions(Exception exception)
    {
        for (var current = Unwrap(exception); current != null; current = Unwrap(current.InnerException))
        {
            yield return current;
        }
    }

    private static Exception Unwrap(Exception exception) =>
        exception is AggregateException { InnerExceptions.Count: > 0 } aggregate
            ? aggregate.Flatten().InnerExceptions[0]
            : exception;

    private static string GetName(Exception exception) => exception is JournalException { Code: var code }
        ? $"{exception.GetType()} ({code})"
        : exception.GetType().ToString();

    private static string Shorten(string text, int maxLength) => text.Length <= maxLength ? text : text[..maxLength];
}
