using System.Collections.Generic;

namespace Vulcanova.Features.Shared.Sharing;

public sealed class ShareCard
{
    public string Highlight { get; init; }
    public string Title { get; init; }
    public string Text { get; init; }
    public IReadOnlyCollection<string> Details { get; init; } = [];
}
