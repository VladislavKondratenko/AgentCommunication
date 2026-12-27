using System.Globalization;
using System.Resources;

namespace AgentCommunication.Telegram.Resources;

/// <summary>Тексти для людини мовою <see cref="CultureInfo.CurrentUICulture"/>; запасна — англійська (X27).</summary>
internal static class Texts
{
    private static readonly ResourceManager Manager = new(typeof(Texts));

    public static string AlreadyLoggedIn => ReadText(nameof(AlreadyLoggedIn));
    public static string AnswerEmpty => ReadText(nameof(AnswerEmpty));
    public static string AnswerNotExpected => ReadText(nameof(AnswerNotExpected));
    public static string CaptionTooLong => ReadText(nameof(CaptionTooLong));
    public static string CodeExpired => ReadText(nameof(CodeExpired));
    public static string CodeWrong => ReadText(nameof(CodeWrong));
    public static string ConnectionLost => ReadText(nameof(ConnectionLost));
    public static string DeliveryUnknown => ReadText(nameof(DeliveryUnknown));
    public static string EmailRequired => ReadText(nameof(EmailRequired));
    public static string EventsMissed => ReadText(nameof(EventsMissed));
    public static string FileMissing => ReadText(nameof(FileMissing));
    public static string FileTooLarge => ReadText(nameof(FileTooLarge));
    public static string FloodWait => ReadText(nameof(FloodWait));
    public static string GroupNotAllowed => ReadText(nameof(GroupNotAllowed));
    public static string GroupUnavailable => ReadText(nameof(GroupUnavailable));
    public static string ImageMissing => ReadText(nameof(ImageMissing));
    public static string ImageTooLarge => ReadText(nameof(ImageTooLarge));
    public static string KeyInvalid => ReadText(nameof(KeyInvalid));
    public static string KeyMissing => ReadText(nameof(KeyMissing));
    public static string KeyRefused => ReadText(nameof(KeyRefused));
    public static string LoginRevoked => ReadText(nameof(LoginRevoked));
    public static string MessageEmpty => ReadText(nameof(MessageEmpty));
    public static string MessageTooLong => ReadText(nameof(MessageTooLong));
    public static string NoConnection => ReadText(nameof(NoConnection));
    public static string NotConnected => ReadText(nameof(NotConnected));
    public static string NotSupergroup => ReadText(nameof(NotSupergroup));
    public static string PasswordWrong => ReadText(nameof(PasswordWrong));
    public static string PhoneBanned => ReadText(nameof(PhoneBanned));
    public static string PhoneInvalid => ReadText(nameof(PhoneInvalid));
    public static string PhoneUnregistered => ReadText(nameof(PhoneUnregistered));
    public static string PlatformNotSupported => ReadText(nameof(PlatformNotSupported));
    public static string ReplyTargetInvalid => ReadText(nameof(ReplyTargetInvalid));
    public static string RightsMissing => ReadText(nameof(RightsMissing));
    public static string SavedLoginUnreadable => ReadText(nameof(SavedLoginUnreadable));
    public static string SessionNotClosed => ReadText(nameof(SessionNotClosed));
    public static string SessionNotDeleted => ReadText(nameof(SessionNotDeleted));
    public static string SessionNotSaved => ReadText(nameof(SessionNotSaved));
    public static string SessionUnreadable => ReadText(nameof(SessionUnreadable));
    public static string StorageFailed => ReadText(nameof(StorageFailed));
    public static string TelegramRefused => ReadText(nameof(TelegramRefused));
    public static string TooManyGroups => ReadText(nameof(TooManyGroups));
    public static string UnexpectedFailure => ReadText(nameof(UnexpectedFailure));
    public static string ConversionUnknown => ReadText(nameof(ConversionUnknown));
    public static string UploadOutdated => ReadText(nameof(UploadOutdated));
    public static string WriteForbidden => ReadText(nameof(WriteForbidden));

    public static string FormatText(string template, object? value)
    {
        return string.Format(CultureInfo.InvariantCulture, template, value);
    }

    private static string ReadText(string key)
    {
        return Manager.GetString(key, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(key);
    }
}
