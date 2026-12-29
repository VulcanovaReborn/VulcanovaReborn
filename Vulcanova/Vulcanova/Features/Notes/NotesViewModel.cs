using Vulcanova.Core.Rx;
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
using Vulcanova.Core.Data;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Notes.NoteDetails;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Notes;

public partial class NotesViewModel : ViewModelBase
{
    public ReactiveCommand<bool, IReadOnlyCollection<Note>> GetNotesEntries { get; }
    public ReactiveCommand<AccountEntityId, Unit> ShowNoteDetails { get; }

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<Note>> _notes;
    private IReadOnlyCollection<Note> Notes => _notes?.Value;

    // ObservableCollection can't be used here: https://github.com/xamarin/Xamarin.Forms/issues/13268
    [Reactive] public partial IReadOnlyCollection<NotesGroup> CurrentPeriodEntries { get; private set; }
    [Reactive] public partial IEnumerable<Period> Periods { get; private set; }
    [Reactive] public partial Period SelectedPeriod { get; private set; }
    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; set; }
    [Reactive] public partial Note SelectedNote { get; set; }

    private readonly INotesService _notesService;

    public NotesViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        AccountAwarePageTitleViewModel accountViewModel,
        INotesService notesService) : base(navigationService)
    {
        _notesService = notesService;

        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        var accountSetObservable = accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull();
        
        accountSetObservable.Select(a => a.Periods)
            .BindTo(this, vm => vm.Periods)
            .DisposeWith(Disposables);

        accountSetObservable.Select(a => a.Periods.CurrentOrLast())
            .BindTo(this, vm => vm.SelectedPeriod)
            .DisposeWith(Disposables);

        GetNotesEntries = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            GetEntries(accountContext.Account.Id, forceSync)
                .SubscribeOn(RxSchedulers.TaskpoolScheduler)
                .TakeUntilOtherAccount(accountContext));

        _notes = GetNotesEntries.ToProperty(this, vm => vm.Notes);

        this.WhenAnyValue(vm => vm.Notes,
                vm => vm.SelectedPeriod)
            .Select(tuple =>
            {
                var notes = tuple.Item1;
                var period = tuple.Item2;
        
                return notes?
                    .Where(n => n.DateModified >= period.Start && n.DateModified <= period.End)
                    .GroupBy(n => n.DateModified)
                    .OrderBy(g => g.Key)
                    .Select(g => new NotesGroup(g.Key, g.ToList()))
                    .ToList()
                    .AsReadOnly();
            })
            .BindTo(this, vm => vm.CurrentPeriodEntries);

        ShowNoteDetails = ReactiveCommand.Create((AccountEntityId noteId) =>
        {
            SelectedNote = CurrentPeriodEntries.SelectMany(e => e).First(n => n.Id == noteId);
            navigationService.NavigateAsync(nameof(NoteDetailsView), (nameof(NoteDetailsView.Note), SelectedNote));

            return Unit.Default;
        });

        accountSetObservable
            .Select(_ => false)
            .InvokeCommandWhenReady(GetNotesEntries)
            .DisposeWith(Disposables);
    }

    private IObservable<IReadOnlyCollection<Note>> GetEntries(int accountId, bool forceSync = false)
    {
        return _notesService.GetNotes(accountId, forceSync)
            .Select(e => e.ToArray());
    }
}