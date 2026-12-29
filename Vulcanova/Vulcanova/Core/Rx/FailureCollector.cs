using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;

namespace Vulcanova.Core.Rx;

public sealed class FailureCollector
{
    private readonly List<Exception> _failures = [];

    public IObservable<T> KeepLastValue<T>(IObservable<T> source) =>
        source
            .Catch((Exception exception) =>
            {
                lock (_failures)
                {
                    _failures.Add(exception);
                }

                return Observable.Empty<T>();
            })
            .DefaultIfEmpty();

    public IObservable<T> FailAfter<T>(IObservable<T> source) =>
        source.Concat(Observable.Defer(() =>
        {
            lock (_failures)
            {
                var failure = _failures.Find(x => new ExceptionDescriptor(x).Kind == ExceptionKind.SessionError)
                              ?? _failures.FirstOrDefault();

                return failure == null ? Observable.Empty<T>() : Observable.Throw<T>(failure);
            }
        }));
}
