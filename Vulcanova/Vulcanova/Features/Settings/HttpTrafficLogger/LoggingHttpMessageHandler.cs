using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reactive;
using System.Reactive.Subjects;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System.Net;

namespace Vulcanova.Features.Settings.HttpTrafficLogger;

public partial class LoggingHttpMessageHandler : DelegatingHandler
{
    public ReadOnlyObservableCollection<HttpTrafficLogEntry> Requests { get; private set; }

    private readonly ObservableCollection<HttpTrafficLogEntry> _requests = new();

    private readonly Subject<Unit> _trafficChanged = new();

    public IObservable<Unit> TrafficChanged => _trafficChanged;

    private static readonly SemaphoreSlim Semaphore = new (1, 1);

    public static LoggingHttpMessageHandler Instance
    {
        get
        {
            Semaphore.Wait();
            try
            {
                return _instance ??= new();
            }
            finally
            {
                Semaphore.Release();
            }
        }
    } 

    private static LoggingHttpMessageHandler _instance;

    private LoggingHttpMessageHandler()
    {
        InnerHandler = new HttpClientHandler();

        Requests = new ReadOnlyObservableCollection<HttpTrafficLogEntry>(_requests);
    }

    public void Record(string method, string url, string requestHeaders, string requestBody, int status,
        string responseHeaders, string responseBody)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = new ByteArrayContent([]) };
        var response = new HttpResponseMessage((HttpStatusCode) status) { RequestMessage = request };

        AddHeaders(requestHeaders, request.Headers, request.Content.Headers);
        AddHeaders(responseHeaders, response.Headers, response.Content.Headers);

        Add(new HttpTrafficLogEntry
        {
            RequestMessage = request,
            RequestBody = requestBody,
            ResponseMessage = response,
            ResponseBody = responseBody
        });
    }

    private static void AddHeaders(string text, HttpHeaders headers, HttpHeaders contentHeaders)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf(": ", StringComparison.Ordinal);
            var (name, value) = (line[..separator], line[(separator + 2)..]);

            if (!headers.TryAddWithoutValidation(name, value))
            {
                contentHeaders.TryAddWithoutValidation(name, value);
            }
        }
    }

    private void Add(HttpTrafficLogEntry entry) => MainThread.BeginInvokeOnMainThread(() =>
    {
        _requests.Insert(0, entry);
        _trafficChanged.OnNext(Unit.Default);
    });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content != null
            ? await request.Content.ReadAsStringAsync()
            : null;

        var entry = new HttpTrafficLogEntry
        {
            RequestMessage = request,
            RequestBody = body
        };

        Add(entry);

        var response = await base.SendAsync(request, cancellationToken);

        body = response.Content != null
            ? await response.Content.ReadAsStringAsync()
            : null;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            entry.ResponseMessage = response;
            entry.ResponseBody = body;
            _trafficChanged.OnNext(Unit.Default);
        });

        return response;
    }
}

public partial class HttpTrafficLogEntry : ReactiveObject
{
    public HttpRequestMessage RequestMessage { get; init; }
    public string RequestBody { get; init; }
    
    [Reactive]
    public partial HttpResponseMessage ResponseMessage { get; set; }
    
    [Reactive]
    public partial string ResponseBody { get; set; }

    public DateTime DateTime { get; } = DateTime.Now;

    public bool Matches(string query) =>
        new[]
        {
            RequestMessage.RequestUri?.ToString(),
            RequestMessage.Method.Method,
            ResponseMessage == null ? null : $"{(int)ResponseMessage.StatusCode} {ResponseMessage.StatusCode}",
            RequestBody,
            ResponseBody
        }.Any(text => text?.Contains(query, StringComparison.OrdinalIgnoreCase) == true);

    public override string ToString()
    {
        var builder = new StringBuilder();
        builder.AppendLine(RequestMessage.RequestUri.ToString());
        builder.AppendLine("Request:");

        foreach (var (key, values) in RequestMessage.GetAllHeaders())
        {
            builder.Append(key);
            builder.Append(": ");
            builder.AppendJoin(", ", values);
            builder.Append(Environment.NewLine);
        }

        builder.AppendLine(RequestBody);
        
        builder.AppendLine("Response:");

        if (ResponseMessage == null)
        {
            builder.AppendLine("Response missing");
        }
        else
        {
            foreach (var (key, values) in ResponseMessage.GetAllHeaders())
            {
                builder.Append(key);
                builder.Append(": ");
                builder.AppendJoin(", ", values);
                builder.Append(Environment.NewLine);
            }

            builder.AppendLine(ResponseBody);
        }

        return builder.ToString();
    }
}

public static class HttpMessageHeaders
{
    public static IEnumerable<KeyValuePair<string, HeaderStringValues>> GetAllHeaders(this HttpRequestMessage request) =>
        Join(request.Headers, request.Content?.Headers);

    public static IEnumerable<KeyValuePair<string, HeaderStringValues>> GetAllHeaders(this HttpResponseMessage response) =>
        Join(response.Headers, response.Content?.Headers);

    private static IEnumerable<KeyValuePair<string, HeaderStringValues>> Join(params HttpHeaders[] headers) =>
        headers.Where(group => group != null).SelectMany(group => group.NonValidated);
}
