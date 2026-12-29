using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Settings.HttpTrafficLogger.Details;

namespace Vulcanova.Features.Settings.HttpTrafficLogger;

public sealed partial class HttpTrafficLoggerViewModel : ViewModelBase
{
    [Reactive] public partial string SearchText { get; set; }

    [Reactive] public partial IEnumerable<HttpTrafficLogEntry> LogEntries { get; private set; }

    public ReactiveCommand<HttpTrafficLogEntry, INavigationResult> ShowEntryDetails { get; }

    public HttpTrafficLoggerViewModel(INavigationService navigationService) : base(navigationService)
    {
        var traffic = LoggingHttpMessageHandler.Instance;
        LogEntries = traffic.Requests;

        this.WhenAnyValue(vm => vm.SearchText)
            .Skip(1)
            .Throttle(TimeSpan.FromMilliseconds(200), RxSchedulers.MainThreadScheduler)
            .Select(text => text?.Trim())
            .DistinctUntilChanged()
            .Select(query => string.IsNullOrEmpty(query)
                ? Observable.Return<IEnumerable<HttpTrafficLogEntry>>(traffic.Requests)
                : traffic.TrafficChanged
                    .StartWith(Unit.Default)
                    .Select(_ => traffic.Requests.Where(entry => entry.Matches(query)).ToArray())
                    .DistinctUntilChanged(entries => entries.Length))
            .Switch()
            .Subscribe(entries => LogEntries = entries)
            .DisposeWith(Disposables);

        ShowEntryDetails = ReactiveCommand.CreateFromTask((HttpTrafficLogEntry entry) =>
            navigationService.NavigateAsync(nameof(HttpTrafficLoggerEntryDetailsView),
                new NavigationParameters
                {
                    { nameof(HttpTrafficLoggerEntryDetailsViewModel.Entry), entry }
                })
            );
    }
}
