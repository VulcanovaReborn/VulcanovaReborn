namespace Vulcanova.Core.Journal;

public sealed class JournalClientProvider
{
    private readonly IJournalClient _client;

    public JournalClientProvider(IJournalClient client)
    {
        _client = client;
    }

    public bool IsAvailable => _client != null;

    public IJournalClient Client => _client ?? throw new JournalException(JournalErrorCode.Unavailable);
}
