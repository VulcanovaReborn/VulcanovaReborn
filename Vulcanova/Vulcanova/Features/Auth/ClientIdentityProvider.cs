using System.Security.Cryptography.X509Certificates;
using Vulcanova.Uonet.Crypto;

namespace Vulcanova.Features.Auth;

public static class ClientIdentityProvider
{
    public static ClientIdentity CreateClientIdentity()
    {
        var (privateKey, cert) = KeyPairGenerator.GenerateKeyPair();

        return new ClientIdentity(new X509Certificate2(cert.GetEncoded()), privateKey);
    }
}
