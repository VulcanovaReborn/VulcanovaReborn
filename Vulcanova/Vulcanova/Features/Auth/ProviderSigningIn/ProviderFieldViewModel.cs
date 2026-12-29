using Microsoft.Maui;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Auth.ProviderSigningIn;

public partial class ProviderFieldViewModel(JournalField definition) : ReactiveObject
{
    public string Key => definition.Key;
    public string Label => definition.Label;
    public JournalFieldKind Kind => definition.Kind;
    public bool IsPassword => Kind == JournalFieldKind.Password;

    public Keyboard Keyboard => Kind switch
    {
        JournalFieldKind.Login => Keyboard.Email,
        JournalFieldKind.Url => Keyboard.Url,
        _ => Keyboard.Plain
    };

    [Reactive] public partial string Text { get; set; } = string.Empty;

    public string Value => IsPassword ? Text : Text.Trim();
}
