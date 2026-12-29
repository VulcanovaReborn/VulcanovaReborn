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
using Vulcanova.Features.Announcements.AnnouncementDetails;
using Vulcanova.Features.Shared;
using Vulcanova.Resources;

namespace Vulcanova.Features.Announcements;

public partial class AnnouncementsViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IReadOnlyCollection<Announcement>> LoadAnnouncements { get; }
    public ReactiveCommand<Announcement, Unit> ShowAnnouncementDetails { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<Announcement>> _entries;
    public IReadOnlyCollection<Announcement> Entries => _entries?.Value;

    [Reactive] public partial string EmptyListText { get; private set; }
    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    public AnnouncementsViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        AccountAwarePageTitleViewModel accountViewModel,
        IAnnouncementsService service) : base(navigationService)
    {
        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        var account = accountContext.WhenAnyValue(ctx => ctx.Account).WhereNotNull();

        LoadAnnouncements = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            service.GetAnnouncements(accountContext.Account, forceSync)
                .Select(Sort)
                .TakeUntilOtherAccount(accountContext));

        _entries = LoadAnnouncements.ToProperty(this, vm => vm.Entries);

        ShowAnnouncementDetails = ReactiveCommand.CreateFromTask(async (Announcement entry) =>
        {
            await navigationService.NavigateAsync(nameof(AnnouncementDetailsView), (nameof(AnnouncementDetailsView.Announcement), entry));
        });

        account
            .Select(x => service.AreAnnouncementsProvided(x) ? Strings.NoAnnouncementsLabel : Strings.NotProvidedByRegisterLabel)
            .BindTo(this, vm => vm.EmptyListText)
            .DisposeWith(Disposables);

        account
            .Select(_ => false)
            .InvokeCommandWhenReady(LoadAnnouncements)
            .DisposeWith(Disposables);
    }

    private static IReadOnlyCollection<Announcement> Sort(IReadOnlyCollection<Announcement> entries)
        => entries.OrderByDescending(x => x.Date).ThenBy(x => x.Id.VulcanId).ToArray();
}
