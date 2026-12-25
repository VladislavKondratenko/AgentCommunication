using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Notices;

/// <summary>Текст причини мовою того, хто читає.</summary>
internal static class NoticeTextBuilder
{
    public static string? BuildText(Notice? notice) =>
        notice is null ? null : Texts.FormatText(FindTemplate(notice.Code), notice.Detail);

    private static string FindTemplate(NoticeCode code)
    {
        return code switch
        {
            NoticeCode.NoConnection => Texts.NoConnection,
            NoticeCode.ConnectionLost => Texts.ConnectionLost,
            NoticeCode.LoginRevoked => Texts.LoginRevoked,
            NoticeCode.FloodWait => Texts.FloodWait,
            NoticeCode.PhoneInvalid => Texts.PhoneInvalid,
            NoticeCode.PhoneBanned => Texts.PhoneBanned,
            NoticeCode.PhoneUnregistered => Texts.PhoneUnregistered,
            NoticeCode.KeyRefused => Texts.KeyRefused,
            NoticeCode.CodeWrong => Texts.CodeWrong,
            NoticeCode.CodeExpired => Texts.CodeExpired,
            NoticeCode.PasswordWrong => Texts.PasswordWrong,
            NoticeCode.WriteForbidden => Texts.WriteForbidden,
            NoticeCode.MessageTooLong => Texts.MessageTooLong,
            NoticeCode.GroupUnavailable => Texts.GroupUnavailable,
            NoticeCode.TelegramRefused => Texts.TelegramRefused,
            NoticeCode.EmailRequired => Texts.EmailRequired,
            NoticeCode.SessionUnreadable => Texts.SessionUnreadable,
            NoticeCode.SavedLoginUnreadable => Texts.SavedLoginUnreadable,
            NoticeCode.SessionNotClosed => Texts.SessionNotClosed,
            NoticeCode.NotSupergroup => Texts.NotSupergroup,
            NoticeCode.SessionNotSaved => Texts.SessionNotSaved,
            NoticeCode.SessionNotDeleted => Texts.SessionNotDeleted,
            NoticeCode.StorageFailed => Texts.StorageFailed,
            _ => Texts.UnexpectedFailure,
        };
    }
}
