using System;
using System.Reactive.Linq;

namespace Vulcanova.Features.Shared;

public static class MonthObservableExtensions
{
    public static IObservable<T> TakeUntilOtherMonth<T>(this IObservable<T> source, DateTime day,
        IObservable<DateTime> selectedDay) =>
        source.TakeUntil(selectedDay.Where(d => (d.Year, d.Month) != (day.Year, day.Month)));
}
