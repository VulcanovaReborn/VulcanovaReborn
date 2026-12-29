using System;
using System.Reactive.Linq;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace Vulcanova.Features.Shared;

public sealed partial class CurrentDay : ReactiveObject
{
    [Reactive] public partial DateTime Date { get; private set; } = DateTime.Today;

    public CurrentDay()
    {
        Observable.Generate(
                DateTime.Today.AddDays(1),
                _ => true,
                date => date.AddDays(1),
                date => date,
                date => new DateTimeOffset(date))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => Update());
    }

    public void Update() => Date = DateTime.Today;

    public IObservable<DateTime> WhenPassed(Func<DateTime> selectedDay) =>
        this.WhenAnyValue(x => x.Date)
            .Buffer(2, 1)
            .Where(days => days.Count == 2 && selectedDay().Date == days[0])
            .Select(days => days[1]);
}
