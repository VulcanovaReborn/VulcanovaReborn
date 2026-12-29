using System.Reactive;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace Vulcanova.Features.Settings.HttpTrafficLogger.Details;

public sealed partial class HttpTrafficLoggerEntryDetailsViewModel : ReactiveObject, IInitialize
{
    [Reactive]
    public partial HttpTrafficLogEntry Entry { get; private set; }
    
    [Reactive] public partial int SelectedTabIndex { get; set; }
    
    public ReactiveCommand<Unit, Unit> CopyDetailsToClipboard { get; }

    public HttpTrafficLoggerEntryDetailsViewModel()
    {
        CopyDetailsToClipboard = ReactiveCommand.CreateFromTask(async (Unit _) =>
        {
            var content = Entry!.ToString();
            await Clipboard.SetTextAsync(content);

            return Unit.Default;
        });
    }

    public void Initialize(INavigationParameters parameters)
    {
        Entry = parameters.GetValue<HttpTrafficLogEntry>(nameof(Entry));
    }
}