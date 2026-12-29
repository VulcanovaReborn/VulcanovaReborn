using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace Vulcanova.Features.Auth;

public static class ClientIdentityStore
{
    private const string PemPrivateKeyItemKey = "PemPrivateKey";
    private const int MissingEntitlementStatus = -34018;

    public static async Task SaveIdentityAsync(ClientIdentity identity)
    {
        var (x509Certificate2, pemPrivateKey) = identity;

        try
        {
            using var x509Store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            x509Store.Open(OpenFlags.ReadWrite);

            x509Store.Add(x509Certificate2);

            await SecureStorage.SetAsync($"{PemPrivateKeyItemKey}_{x509Certificate2.Thumbprint}", pemPrivateKey);
        }
        catch (Exception ex) when (IsMissingEntitlement(ex))
        {
            var payload = new StoredClientIdentity(
                Convert.ToBase64String(x509Certificate2.RawData),
                pemPrivateKey);

            var json = JsonSerializer.Serialize(payload);
            await File.WriteAllTextAsync(GetFallbackFilePath(x509Certificate2.Thumbprint), json);
        }
    }

    public static async Task<ClientIdentity> GetIdentityAsync(string thumbprint)
    {
        try
        {
            using var x509Store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            x509Store.Open(OpenFlags.ReadOnly);

            var certs = x509Store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);

            if (certs.Count > 0)
            {
                var pemPrivateKey = await SecureStorage.GetAsync($"{PemPrivateKeyItemKey}_{thumbprint}");

                if (pemPrivateKey != null)
                {
                    return new ClientIdentity(certs[0], pemPrivateKey);
                }
            }
        }
        catch (Exception ex) when (IsMissingEntitlement(ex))
        {
        }

        var fallbackPath = GetFallbackFilePath(thumbprint);
        if (!File.Exists(fallbackPath))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(fallbackPath);
        var stored = JsonSerializer.Deserialize<StoredClientIdentity>(json);

        if (stored?.CertificateBase64 == null || stored.PemPrivateKey == null)
        {
            return null;
        }

        var cert = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(stored.CertificateBase64));
        return new ClientIdentity(cert, stored.PemPrivateKey);
    }

    private static string GetFallbackFilePath(string thumbprint)
        => Path.Combine(FileSystem.AppDataDirectory, $"client_identity_{thumbprint}.json");

    internal static bool IsMissingEntitlement(Exception ex)
        => ex.HResult == MissingEntitlementStatus
           || ex.Message.Contains("entitlement", StringComparison.OrdinalIgnoreCase)
           || ex.Message.Contains("MissingEntitlement", StringComparison.OrdinalIgnoreCase)
           || ex.Message.Contains("-34018", StringComparison.Ordinal)
           || (ex is CryptographicException && ex.InnerException != null && IsMissingEntitlement(ex.InnerException));

    private sealed record StoredClientIdentity(string CertificateBase64, string PemPrivateKey);
}

public record ClientIdentity(X509Certificate2 Certificate, string PemPrivateKey);
