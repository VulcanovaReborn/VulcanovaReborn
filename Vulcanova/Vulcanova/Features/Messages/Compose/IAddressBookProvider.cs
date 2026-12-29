using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vulcanova.Features.Messages.Compose;

public interface IAddressBookProvider
{
    IObservable<IEnumerable<AddressBookEntry>> GetAddressBookEntriesForBox(int accountId, Guid messageBoxId,
        bool forceSync = false);

    Task RemoveEntriesInBoxAsync(Guid messageBoxId);
}
