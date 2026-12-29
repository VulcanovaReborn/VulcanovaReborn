using System;
using Vulcanova.Resources;

namespace Vulcanova.Core.Journal;

public enum JournalErrorCode
{
    Unknown,
    Unavailable,
    NetworkError,
    ServerError,
    SessionExpired,
    InvalidCredentials,
    ConsentRequired,
    EmailNotConfirmed,
    NoStudents,
    RecipientNotFound,
    JustificationRejected,
    InvalidAddress,
    InvalidToken,
    InvalidPin,
    InvalidClock,
    VerificationRequired,
    UnsupportedAccount,
    AccessBlocked,
    InvalidApiKey,
    InvalidQrCode
}

public sealed class JournalException : Exception
{
    public JournalErrorCode Code { get; }

    public string SessionId { get; }

    public JournalException(JournalErrorCode code, string sessionId = null) : base(GetMessage(code))
    {
        Code = code;
        SessionId = sessionId;
    }

    private static string GetMessage(JournalErrorCode code) => code switch
    {
        JournalErrorCode.Unavailable => Strings.JournalErrorUnavailable,
        JournalErrorCode.NetworkError => Strings.JournalErrorNetwork,
        JournalErrorCode.ServerError => Strings.JournalErrorServer,
        JournalErrorCode.SessionExpired => Strings.SessionErrorAlertMessage,
        JournalErrorCode.InvalidCredentials => Strings.JournalErrorInvalidCredentials,
        JournalErrorCode.ConsentRequired => Strings.JournalErrorConsentRequired,
        JournalErrorCode.EmailNotConfirmed => Strings.JournalErrorEmailNotConfirmed,
        JournalErrorCode.NoStudents => Strings.JournalErrorNoStudents,
        JournalErrorCode.RecipientNotFound => Strings.JournalErrorRecipientNotFound,
        JournalErrorCode.JustificationRejected => Strings.JournalErrorJustificationRejected,
        JournalErrorCode.InvalidAddress => Strings.JournalErrorInvalidAddress,
        JournalErrorCode.InvalidToken => Strings.JournalErrorInvalidToken,
        JournalErrorCode.InvalidPin => Strings.JournalErrorInvalidPin,
        JournalErrorCode.InvalidClock => Strings.JournalErrorInvalidClock,
        JournalErrorCode.VerificationRequired => Strings.JournalErrorVerificationRequired,
        JournalErrorCode.UnsupportedAccount => Strings.JournalErrorUnsupportedAccount,
        JournalErrorCode.AccessBlocked => Strings.JournalErrorAccessBlocked,
        JournalErrorCode.InvalidApiKey => Strings.JournalErrorInvalidApiKey,
        JournalErrorCode.InvalidQrCode => Strings.JournalErrorInvalidQrCode,
        _ => Strings.JournalErrorUnknown
    };
}
