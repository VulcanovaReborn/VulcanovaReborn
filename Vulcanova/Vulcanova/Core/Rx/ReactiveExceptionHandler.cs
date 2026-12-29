using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using ReactiveUI;
using Vulcanova.Uonet.Api;
using Vulcanova.Core.Journal;
using Vulcanova.Features.Analytics;

namespace Vulcanova.Core.Rx;

public class ReactiveExceptionHandler : IObserver<Exception>
{
    private static readonly TimeSpan CollectionTime = TimeSpan.FromSeconds(1);

    private readonly List<ExceptionDescriptor> _waiting = [];
    private ExceptionDescriptor _displayed;
    private bool _isDisplaying;
    private readonly Lazy<ErrorReporter> _errorReporter;

    public ReactiveExceptionHandler(Lazy<ErrorReporter> errorReporter)
    {
        _errorReporter = errorReporter;
    }

    public void OnNext(Exception value)
    {
        if (Debugger.IsAttached) Debugger.Break();
        Report(new ExceptionDescriptor(value));
    }

    public void OnError(Exception error)
    {
        if (Debugger.IsAttached) Debugger.Break();
        Report(new ExceptionDescriptor(error));
    }

    public void OnCompleted()
    {
    }

    private void Report(ExceptionDescriptor descriptor)
    {
        _errorReporter.Value.Report(descriptor.Exception);

        lock (_waiting)
        {
            if (_waiting.Append(_displayed).Any(x => x?.IsSameProblemAs(descriptor) == true))
            {
                return;
            }

            _waiting.Add(descriptor);

            if (_isDisplaying)
            {
                return;
            }

            _isDisplaying = true;
        }

        _ = DisplayWaitingAsync();
    }

    private async Task DisplayWaitingAsync()
    {
        await Task.Delay(CollectionTime).ConfigureAwait(false);

        while (TakeNext() is { } descriptor)
        {
            try
            {
                await Observable.Defer(() => Interactions.Errors.Handle(descriptor))
                    .SubscribeOn(RxSchedulers.MainThreadScheduler);
            }
            catch (Exception exception)
            {
                Trace.WriteLine($"Failed to display an error: {exception}");
            }
        }
    }

    private ExceptionDescriptor TakeNext()
    {
        lock (_waiting)
        {
            _displayed = _waiting.Find(x => x.Kind == ExceptionKind.SessionError) ?? _waiting.FirstOrDefault();
            _isDisplaying = _displayed != null;
            _waiting.Remove(_displayed);

            return _displayed;
        }
    }
}

public class ExceptionDescriptor
{
    public ExceptionKind Kind { get; }
    public bool ShouldBeTracked => Kind is ExceptionKind.Other or ExceptionKind.VulcanError;
    public Exception Exception { get; }

    public ExceptionDescriptor(Exception e)
    {
        Kind = e switch
        {
            VulcanException { StatusCode: 108 } => ExceptionKind.SessionError,
            VulcanException => ExceptionKind.VulcanError,
            JournalException { Code: JournalErrorCode.SessionExpired } => ExceptionKind.SessionError,
            _ => ExceptionKind.Other
        };
        Exception = e;
    }

    public bool IsSameProblemAs(ExceptionDescriptor other) =>
        Kind == other.Kind
        && Exception.Message == other.Exception.Message
        && (Exception as JournalException)?.SessionId == (other.Exception as JournalException)?.SessionId;
}

public enum ExceptionKind
{
    SessionError,
    VulcanError,
    Other
}
