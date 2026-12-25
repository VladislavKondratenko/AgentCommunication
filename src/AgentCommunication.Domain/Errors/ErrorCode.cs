namespace AgentCommunication.Domain.Errors;

/// <summary>Причина відмови: частина протоколу з фоновим процесом.</summary>
public enum ErrorCode
{
    Unknown = 0,
    InvalidInput = 1,
    NotConnected = 2,
    ProjectNotFound = 3,
    GroupNotAllowed = 4,
    GroupNotSupergroup = 5,
    LimitReached = 6,
    Paused = 7,
    ClaimNotFound = 8,
    NotClaimOwner = 9,
    DeliveryUnknown = 10,
    HostUnavailable = 11,
    TelegramFailed = 12,
    Internal = 13,
    OrchestratorTaken = 14,
    DialogFinished = 15,
}
