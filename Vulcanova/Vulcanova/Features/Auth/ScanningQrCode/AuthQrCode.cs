using Vulcanova.Core.Journal;
using System.Security.Cryptography;
using System;

namespace Vulcanova.Features.Auth.ScanningQrCode;

public record AuthQrCode(string ApiAddress, string Token)
{
    public static AuthQrCode FromQrString(string qr)
    {
        var values = Decode(qr).Split('#');

        if (values.Length != 4 || !Uri.IsWellFormedUriString(values[1], UriKind.Absolute))
        {
            throw new JournalException(JournalErrorCode.InvalidQrCode);
        }

        return new AuthQrCode(values[1], values[2]);
    }

    private static string Decode(string qr)
    {
        try
        {
            return QrCodeDecoder.DecodeQrCode(qr);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            throw new JournalException(JournalErrorCode.InvalidQrCode);
        }
    }
}