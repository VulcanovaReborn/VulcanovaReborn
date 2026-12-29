using System;
using System.Reactive.Linq;
using ReactiveUI;

namespace Vulcanova.Features.Shared;

public static class AccountContextExtensions
{
    public static IObservable<T> TakeUntilOtherAccount<T>(this IObservable<T> source, AccountContext context) =>
        source.TakeUntil(context.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .Select(account => account.Id)
            .DistinctUntilChanged()
            .Skip(1));
}
