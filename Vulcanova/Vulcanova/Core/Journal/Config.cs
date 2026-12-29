using Prism.Ioc;

namespace Vulcanova.Core.Journal;

public static partial class Config
{
    public static void RegisterJournal(this IContainerRegistry container)
    {
        IJournalClient client = null;
        CreateClient(ref client);

        container.RegisterInstance(new JournalClientProvider(client));
    }

    static partial void CreateClient(ref IJournalClient client);
}
