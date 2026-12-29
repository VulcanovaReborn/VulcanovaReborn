using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.Shared;

public partial class AccountContext : ReactiveObject
{
    [Reactive] public partial Account Account { get; set; }
}