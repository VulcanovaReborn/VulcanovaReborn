using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using Vulcanova.Features.Auth;

namespace Vulcanova.Core.Journal;

public static class JournalSessionStore
{
    public static async Task SaveAsync(string sessionId, string credentials)
    {
        try
        {
            await SecureStorage.SetAsync(GetKey(sessionId), credentials);
        }
        catch (Exception ex) when (ClientIdentityStore.IsMissingEntitlement(ex))
        {
            await File.WriteAllTextAsync(GetFallbackFilePath(sessionId), credentials);
        }
    }

    public static async Task<string> GetAsync(string sessionId)
    {
        try
        {
            if (await SecureStorage.GetAsync(GetKey(sessionId)) is { } credentials)
            {
                return credentials;
            }
        }
        catch (Exception ex) when (ClientIdentityStore.IsMissingEntitlement(ex))
        {
        }

        var fallbackPath = GetFallbackFilePath(sessionId);

        return File.Exists(fallbackPath) ? await File.ReadAllTextAsync(fallbackPath) : null;
    }

    public static void Remove(string sessionId)
    {
        try
        {
            SecureStorage.Remove(GetKey(sessionId));
        }
        catch (Exception ex) when (ClientIdentityStore.IsMissingEntitlement(ex))
        {
        }

        File.Delete(GetFallbackFilePath(sessionId));
    }

    private static string GetKey(string sessionId) => $"JournalSession_{sessionId}";

    private static string GetFallbackFilePath(string sessionId)
        => Path.Combine(FileSystem.AppDataDirectory, $"journal_session_{sessionId}.json");
}
