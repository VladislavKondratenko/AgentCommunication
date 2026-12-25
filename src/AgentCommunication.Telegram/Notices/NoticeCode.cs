namespace AgentCommunication.Telegram.Notices;

/// <summary>Назва значення — ключ тексту в Resources.</summary>
internal enum NoticeCode
{
    None = 0,
    NoConnection = 1,
    ConnectionLost = 2,
    LoginRevoked = 3,
    FloodWait = 4,
    PhoneInvalid = 5,
    PhoneBanned = 6,
    PhoneUnregistered = 7,
    KeyRefused = 8,
    CodeWrong = 9,
    CodeExpired = 10,
    PasswordWrong = 11,
    WriteForbidden = 12,
    MessageTooLong = 13,
    GroupUnavailable = 14,
    TelegramRefused = 15,
    EmailRequired = 16,
    SessionUnreadable = 17,
    SavedLoginUnreadable = 18,
    SessionNotClosed = 19,
    UnexpectedFailure = 20,
    NotSupergroup = 21,
    SessionNotSaved = 22,
    SessionNotDeleted = 23,
    StorageFailed = 24,
    RightsMissing = 25,
    TooManyGroups = 26,
}
