using System.Reactive;
using Prism.Navigation;
using ReactiveUI;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Shared.Sharing;
using Vulcanova.Resources;

namespace Vulcanova.Features.Notes.NoteDetails;

public sealed class NoteDetailsViewModel : ViewModelBase
{
    public ReactiveCommand<Note, Unit> ShareNote { get; }

    public NoteDetailsViewModel(INavigationService navigationService, ImageSharer imageSharer) : base(navigationService)
    {
        ShareNote = ReactiveCommand.CreateFromTask((Note note) => imageSharer.ShareAsync(CreateShareCard(note)));
    }

    private static ShareCard CreateShareCard(Note note)
    {
        var kind = note.NoteOrCategoryPositive switch
        {
            true => Strings.NotePositiveLabel,
            false => Strings.NoteNegativeLabel,
            _ => null
        };

        return new ShareCard
        {
            Title = string.IsNullOrWhiteSpace(note.CategoryName) ? kind ?? Strings.NotesTabTitle : note.CategoryName,
            Text = HtmlText.ToPlainText(note.Content) ?? string.Empty,
            Details =
            [
                note.DateModified.ToShortDateString(),
                note.Points is { } points ? $"{Strings.NotePointsLabel.TrimEnd()}: {points}" : null
            ]
        };
    }
}
