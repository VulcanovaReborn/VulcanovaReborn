using System.Collections.Generic;

namespace Vulcanova.Core.Journal;

public sealed record JournalProvider(
    string Id,
    string Name,
    string Description,
    string Hint,
    string Icon,
    IReadOnlyList<JournalField> Fields,
    bool SupportsAccessCode = false,
    IReadOnlyList<JournalAddress> Addresses = null)
{
    public bool HasAddresses => Addresses is { Count: > 0 };
}

public sealed record JournalAddress(string Name, string Url);

public sealed record JournalField(string Key, string Label, JournalFieldKind Kind);

public enum JournalFieldKind
{
    Text,
    Login,
    Password,
    Url
}
