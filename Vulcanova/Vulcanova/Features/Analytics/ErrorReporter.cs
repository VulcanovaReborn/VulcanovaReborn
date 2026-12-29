using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Reactive.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using ReactiveUI;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Notices;
using Vulcanova.Features.Settings;

namespace Vulcanova.Features.Analytics;

public sealed class ErrorReporter
{
    private const int MaxWaitingReports = 20;

    private static readonly string FilePath = Path.Combine(FileSystem.AppDataDirectory, "error-reports.json");

    private readonly LanternClient _client;
    private readonly AppSettings _settings;
    private readonly InstallReporter _installReporter;
    private readonly HashSet<ErrorReport> _reported = [];
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _sendSemaphore = new(1, 1);

    public ErrorReporter(LanternClient client, AppSettings settings, InstallReporter installReporter)
    {
        _client = client;
        _settings = settings;
        _installReporter = installReporter;

        settings.WhenAnyValue(x => x.ReportErrors, x => x.ReportCrashes)
            .Skip(1)
            .Subscribe(_ => ForgetDisallowed());
    }

    public void ReportUnhandledExceptions()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                Report(exception, isCrash: true);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) => Report(args.Exception);
    }

    public void Report(Exception exception, bool isCrash = false)
    {
        try
        {
            if (!_client.IsConfigured || !isCrash && !IsUnexpected(exception))
            {
                return;
            }

            var report = ErrorReport.Create(exception, isCrash);

            if (!IsAllowed(report) || !TryRemember(report))
            {
                return;
            }

            UpdateWaiting(reports => reports.Append(report).TakeLast(MaxWaitingReports));
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Failed to report an error: {e}");
            return;
        }

        if (!isCrash)
        {
            _ = SendWaitingAsync();
        }
    }

    public async Task SendWaitingAsync()
    {
        if (!_client.IsConfigured || !_settings.IsAnalyticsIntroduced || !await _sendSemaphore.WaitAsync(0))
        {
            return;
        }

        try
        {
            ForgetDisallowed();

            while (GetWaiting().FirstOrDefault(IsAllowed) is { } report)
            {
                await SendAsync(report);
                UpdateWaiting(reports => reports.Where(x => x != report));
            }
        }
        catch (Exception e) when (LanternClient.IsUnavailable(e))
        {
            // The report waits for the next app start.
        }
        finally
        {
            _sendSemaphore.Release();
        }
    }

    private void ForgetDisallowed()
    {
        try
        {
            UpdateWaiting(reports => reports.Where(IsAllowed));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Failed to remove error reports: {e}");
        }
    }

    private async Task SendAsync(ErrorReport report)
    {
        try
        {
            await _client.ReportErrorAsync(report with { InstallId = _installReporter.GetInstallId() });
        }
        catch (HttpRequestException e) when (e.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge)
        {
            Trace.WriteLine("The error report was rejected.");
        }
    }

    private bool IsAllowed(ErrorReport report) => report.IsCrash ? _settings.ReportCrashes : _settings.ReportErrors;

    private bool TryRemember(ErrorReport report)
    {
        lock (_lock)
        {
            return _reported.Add(report);
        }
    }

    private static bool IsUnexpected(Exception exception) =>
        ErrorReport.GetNestedExceptions(exception).All(x => x is not (HttpRequestException or HttpIOException
            or SocketException or OperationCanceledException or TimeoutException)
            && x is not JournalException { Code: not JournalErrorCode.Unknown });

    private ErrorReport[] GetWaiting()
    {
        lock (_lock)
        {
            return Read();
        }
    }

    private void UpdateWaiting(Func<IEnumerable<ErrorReport>, IEnumerable<ErrorReport>> update)
    {
        lock (_lock)
        {
            var reports = update(Read()).ToArray();

            if (reports.Length == 0)
            {
                File.Delete(FilePath);
                return;
            }

            File.WriteAllText(FilePath, JsonSerializer.Serialize(reports, LanternJsonContext.Default.ErrorReportArray));
        }
    }

    private static ErrorReport[] Read()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize(File.ReadAllText(FilePath), LanternJsonContext.Default.ErrorReportArray) ?? []
                : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
