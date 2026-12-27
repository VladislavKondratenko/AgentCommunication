using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Внутрішня помилка → доменна; викликається в запиті, тож мова тексту — мова того, хто питав.</summary>
internal static class GatewayErrors
{
    public static DomainException ConvertToDomain(GatewayException exception)
    {
        ErrorCode code = exception.Failure switch
        {
            GatewayFailure.Unavailable or GatewayFailure.Revoked => ErrorCode.NotConnected,
            GatewayFailure.NotSupergroup => ErrorCode.GroupNotSupergroup,
            GatewayFailure.InvalidRequest => ErrorCode.InvalidInput,
            GatewayFailure.Storage => ErrorCode.Internal,
            _ => ErrorCode.TelegramFailed,
        };
        string text = NoticeTextBuilder.BuildText(exception.Notice) ?? Texts.UnexpectedFailure;
        TimeSpan? retryAfter = exception.Failure is GatewayFailure.Flood ? exception.RetryAfter : null;
        return new(code, text) { RetryAfter = retryAfter };
    }

    public static DomainException BuildNotConnected() => new(ErrorCode.NotConnected, Texts.NotConnected);
}
