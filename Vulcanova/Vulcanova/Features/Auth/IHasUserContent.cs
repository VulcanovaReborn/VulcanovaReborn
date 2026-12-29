using System.Threading.Tasks;

namespace Vulcanova.Features.Auth;

public interface IHasUserContent
{
    Task MoveUserContentAsync(int fromAccountId, int toAccountId);
}
