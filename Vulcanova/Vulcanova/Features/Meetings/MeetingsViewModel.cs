using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Meetings.MeetingDetails;
using Vulcanova.Features.Shared;
using Vulcanova.Resources;

namespace Vulcanova.Features.Meetings;

public partial class MeetingsViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IReadOnlyCollection<Meeting>> LoadMeetings { get; }
    public ReactiveCommand<Meeting, Unit> ShowMeetingDetails { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<Meeting>> _entries;
    public IReadOnlyCollection<Meeting> Entries => _entries?.Value;

    [Reactive] public partial string EmptyListText { get; private set; }
    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    public MeetingsViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        AccountAwarePageTitleViewModel accountViewModel,
        IMeetingsService service) : base(navigationService)
    {
        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        var account = accountContext.WhenAnyValue(ctx => ctx.Account).WhereNotNull();

        LoadMeetings = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            service.GetMeetings(accountContext.Account, forceSync)
                .Select(Sort)
                .TakeUntilOtherAccount(accountContext));

        _entries = LoadMeetings.ToProperty(this, vm => vm.Entries);

        ShowMeetingDetails = ReactiveCommand.CreateFromTask(async (Meeting entry) =>
        {
            await navigationService.NavigateAsync(nameof(MeetingDetailsView), (nameof(MeetingDetailsView.Meeting), entry));
        });

        account
            .Select(x => service.AreMeetingsProvided(x) ? Strings.NoMeetingsLabel : Strings.NotProvidedByRegisterLabel)
            .BindTo(this, vm => vm.EmptyListText)
            .DisposeWith(Disposables);

        account
            .Select(_ => false)
            .InvokeCommandWhenReady(LoadMeetings)
            .DisposeWith(Disposables);
    }

    private static IReadOnlyCollection<Meeting> Sort(IReadOnlyCollection<Meeting> entries)
        => entries.OrderByDescending(x => x.Date).ThenBy(x => x.Id.VulcanId).ToArray();
}
