using System.Reactive;
using System;
using System.Linq.Expressions;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using ReactiveMarbles.ObservableEvents;
using ReactiveUI;

namespace Vulcanova.Core.Rx;

public static class RxUiExtensions
{
    public static void SubscribeAndIgnoreErrors<T>(this IObservable<T> observable)
        => observable.Subscribe(_ => { }, _ => { });

    // InvokeCommand drops the parameters that arrive while the command is still executing.
    public static IDisposable InvokeCommandWhenReady<TParam, TResult>(this IObservable<TParam> parameters,
        ReactiveCommand<TParam, TResult> command)
        => parameters
            .Select(parameter => command.CanExecute
                .Where(canExecute => canExecute)
                .Take(1)
                .Select(_ => parameter))
            .Switch()
            .Select(parameter => command.Execute(parameter).Catch(Observable.Empty<TResult>()))
            .Merge()
            .Subscribe();

    public static IObservable<TResult> ConcatMapThenFail<TSource, TResult>(this IObservable<TSource> source,
        Func<TSource, IObservable<TResult>> selector)
        => source
            .Materialize()
            .Select(notification => notification.Kind switch
            {
                NotificationKind.OnNext => selector(notification.Value),
                NotificationKind.OnError => Observable.Throw<TResult>(notification.Exception),
                _ => Observable.Empty<TResult>()
            })
            .Concat();

    public static IDisposable BindForceRefresh<TView>(
        this TView view,
        RefreshView refreshView,
        Expression<Func<TView, ICommand>> commandSelector,
        bool dontSetIsRefreshingToTrue = false)
        where TView : class, IViewFor
    {
        var disposable = new CompositeDisposable();

        refreshView.Events().Refreshing
            .Select(_ => true)
            .InvokeCommand(view, commandSelector)
            .DisposeWith(disposable);

        view.WhenAnyValue(commandSelector)
            .WhereNotNull()
            .Subscribe(cmd => ((IReactiveCommand)cmd).IsExecuting
                .Subscribe(value =>
                {
                    if (!value || (!dontSetIsRefreshingToTrue && IsOnScreen(refreshView)))
                    {
                        refreshView.IsRefreshing = value;
                    }
                })
                .DisposeWith(disposable))
            .DisposeWith(disposable);

        return disposable;
    }

    // On iOS, a refresh indicator started on a page that is not displayed leaves the page content shifted down.
    private static bool IsOnScreen(RefreshView refreshView)
#if IOS
        => refreshView.Handler?.PlatformView is UIKit.UIView { Window: not null };
#else
        => true;
#endif

    public static IDisposable OneWayBind<TViewModel, TView, TVMProp, TVProp>(
        this TView view,
        TViewModel viewModel,
        Expression<Func<TViewModel, TVMProp>> vmProperty,
        Expression<Func<TView, TVProp>> viewProperty,
        TimeSpan delay)
        where TView : class, IViewFor
    {
        return view.WhenAnyValue(v => (TViewModel)v.ViewModel)
            .WhereNotNull()
            .Delay(delay)
            .Select(vm => vm.WhenAnyValue(vmProperty))
            .Switch()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .BindTo(view, viewProperty);
    }

    public static IDisposable OneWayBind<TViewModel, TView, TVMProp, TVProp>(
        this TView view,
        TViewModel viewModel,
        Expression<Func<TViewModel, TVMProp>> vmProperty,
        Expression<Func<TView, TVProp>> viewProperty,
        Func<TVMProp, TVProp> selector,
        TimeSpan delay)
        where TView : class, IViewFor
    {
        return view.WhenAnyValue(v => (TViewModel)v.ViewModel)
            .WhereNotNull()
            .Delay(delay)
            .Select(vm => vm.WhenAnyValue(vmProperty))
            .Switch()
            .Select(selector)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .BindTo(view, viewProperty);
    }
}
