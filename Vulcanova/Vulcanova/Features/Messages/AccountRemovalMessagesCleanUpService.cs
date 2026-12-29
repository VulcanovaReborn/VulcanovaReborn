using Vulcanova.Features.Messages.Compose;
using System.Threading.Tasks;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Messages;

public sealed class AccountRemovalMessagesCleanUpService : IHasAccountRemovalCleanup
{
    private readonly IMessageBoxesRepository _messageBoxesRepository;
    private readonly IMessagesRepository _messagesRepository;
    private readonly IAddressBookProvider _addressBookProvider;

    public AccountRemovalMessagesCleanUpService(IMessageBoxesRepository messageBoxesRepository, IMessagesRepository messagesRepository, IAddressBookProvider addressBookProvider)
    {
        _messageBoxesRepository = messageBoxesRepository;
        _messagesRepository = messagesRepository;
        _addressBookProvider = addressBookProvider;
    }

    public async Task DoPostRemovalCleanUpAsync(int accountId)
    {
        var messageBoxes = await _messageBoxesRepository.GetMessageBoxesForAccountAsync(accountId);

        foreach (var box in messageBoxes)
        {
            await _messagesRepository.DeleteMessagesInBoxAsync(box.GlobalKey);
            await _addressBookProvider.RemoveEntriesInBoxAsync(box.GlobalKey);
        }

        await _messageBoxesRepository.DeleteMessageBoxesForAccountAsync(accountId);
    }
}