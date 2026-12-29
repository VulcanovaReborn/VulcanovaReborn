using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using Prism.Services;
using Vulcanova.Resources;

namespace Vulcanova.Features.Shared.Sharing;

public sealed class ImageSharer
{
    private readonly IPageDialogService _dialogService;

    public ImageSharer(IPageDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public async Task ShareAsync(ShareCard card)
    {
        var choice = await _dialogService.DisplayActionSheetAsync(Strings.ShareFormatTitle, Strings.CommonCancel, null,
            Strings.ShareFormatSquare, Strings.ShareFormatStory);

        ShareImageFormat? format = choice switch
        {
            _ when choice == Strings.ShareFormatSquare => ShareImageFormat.Square,
            _ when choice == Strings.ShareFormatStory => ShareImageFormat.Story,
            _ => null
        };

        if (format == null)
        {
            return;
        }

        var file = Path.Combine(FileSystem.CacheDirectory, "vulcanova.png");

        await File.WriteAllBytesAsync(file, ShareImageGenerator.Draw(card, format.Value));

        await Share.RequestAsync(new ShareFileRequest
        {
            Title = Strings.CommonShare,
            File = new ShareFile(file)
        });
    }
}
