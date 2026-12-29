using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using Microsoft.Maui.Storage;
using ReactiveUI;
using Vulcanova.Features.Auth;

namespace Vulcanova.Features.Settings.ProfilePhoto;

public sealed class ProfilePhotoStore : IHasAccountRemovalCleanup, IHasUserContent
{
    private const int PhotoSize = 512;

    private static string PhotosDirectory => Path.Combine(FileSystem.AppDataDirectory, "profile-photos");

    public string GetPath(int accountId) => GetPhotos(accountId).LastOrDefault();

    public async Task SaveAsync(int accountId, Stream photo)
    {
        using var image = PlatformImage.FromStream(photo) ?? throw new InvalidDataException("The photo is not an image.");
        using var resized = image.Downsize(PhotoSize);

        Directory.CreateDirectory(PhotosDirectory);

        var previousPhotos = GetPhotos(accountId);
        var path = Path.Combine(PhotosDirectory, $"{accountId}-{DateTime.UtcNow.Ticks}.jpg");

        await File.WriteAllBytesAsync(path, await resized.AsBytesAsync(ImageFormat.Jpeg, 0.9f));

        Delete(previousPhotos);
        MessageBus.Current.SendMessage(new ProfilePhotoChangedEvent(accountId));
    }

    public void Remove(int accountId)
    {
        Delete(GetPhotos(accountId));
        MessageBus.Current.SendMessage(new ProfilePhotoChangedEvent(accountId));
    }

    Task IHasUserContent.MoveUserContentAsync(int fromAccountId, int toAccountId)
    {
        if (GetPath(fromAccountId) is { } photo)
        {
            File.Move(photo, Path.Combine(PhotosDirectory, $"{toAccountId}-{DateTime.UtcNow.Ticks}.jpg"));
        }

        return Task.CompletedTask;
    }

    Task IHasAccountRemovalCleanup.DoPostRemovalCleanUpAsync(int accountId)
    {
        Delete(GetPhotos(accountId));

        return Task.CompletedTask;
    }

    private static string[] GetPhotos(int accountId) =>
        Directory.Exists(PhotosDirectory)
            ? Directory.GetFiles(PhotosDirectory, $"{accountId}-*.jpg").Order(StringComparer.Ordinal).ToArray()
            : [];

    private static void Delete(string[] photos) => Array.ForEach(photos, File.Delete);
}
