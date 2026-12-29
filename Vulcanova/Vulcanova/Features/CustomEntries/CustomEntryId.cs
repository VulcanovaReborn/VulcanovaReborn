using Vulcanova.Core.Data;

namespace Vulcanova.Features.CustomEntries;

public static class CustomEntryId
{
    public static AccountEntityId Create(int accountId)
    {
        var id = LocalEntityId.Create(accountId);
        id.VulcanId = -id.VulcanId;

        return id;
    }
}
