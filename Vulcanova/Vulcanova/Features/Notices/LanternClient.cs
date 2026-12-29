using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Vulcanova.Features.Analytics;
using Vulcanova.Features.Settings.HttpTrafficLogger;

namespace Vulcanova.Features.Notices;

public sealed class LanternClient
{
    private static readonly string Url = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(x => x.Key == "LanternUrl")?.Value;

    private readonly HttpClient _httpClient = new(LoggingHttpMessageHandler.Instance, disposeHandler: false)
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    public bool IsConfigured => !string.IsNullOrEmpty(Url);

    public static bool IsUnavailable(Exception exception) =>
        exception is HttpRequestException or OperationCanceledException or IOException or JsonException or NotSupportedException;

    public async Task<Notice[]> GetNoticesAsync()
    {
        var list = await _httpClient.GetFromJsonAsync(GetUri("notices"), LanternJsonContext.Default.NoticeList);

        return list?.Notices ?? throw new JsonException("The list of notices is missing.");
    }

    public async Task ReportInstallAsync(InstallReport report)
    {
        using var response = await _httpClient.PostAsJsonAsync(GetUri("installs"), report,
            LanternJsonContext.Default.InstallReport);

        response.EnsureSuccessStatusCode();
    }

    public async Task ReportErrorAsync(ErrorReport report)
    {
        using var response = await _httpClient.PostAsJsonAsync(GetUri("errors"), report,
            LanternJsonContext.Default.ErrorReport);

        response.EnsureSuccessStatusCode();
    }

    private static string GetUri(string resource) => $"{Url.TrimEnd('/')}/api/{resource}";
}

public sealed record NoticeList(Notice[] Notices);

public sealed record InstallReport(Guid Id, string Platform, string OsVersion, string AppVersion, string[] Backends);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(NoticeList))]
[JsonSerializable(typeof(InstallReport))]
[JsonSerializable(typeof(ErrorReport))]
[JsonSerializable(typeof(ErrorReport[]))]
internal sealed partial class LanternJsonContext : JsonSerializerContext;
