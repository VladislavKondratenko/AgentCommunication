using System.Globalization;
using AgentCommunication.Telegram.Notices;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Переклад винятків бібліотеки; усе, що не є чіткою відмовою Telegram, вважається невідомим результатом.</summary>
internal static class LibraryFailureMapper
{
    private const int ServerFailureCode = 500;
    private const int UnauthorizedCode = 401;
    private const int FloodCode = 420;
    private const string DuplicatedKeyError = "AUTH_KEY_DUPLICATED";

    public static GatewayException ConvertFailure(Exception exception)
    {
        return exception switch
        {
            GatewayException known => known,
            RpcException answer => ConvertAnswer(answer),
            _ => new(GatewayFailure.Unavailable, NoticeCode.NoConnection),
        };
    }

    private static GatewayException ConvertAnswer(RpcException answer)
    {
        if (answer.Code == FloodCode)
        {
            return ConvertFlood(answer);
        }

        if (IsUnknownOutcome(answer))
        {
            return new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        }

        bool isRevoked = answer.Code == UnauthorizedCode || answer.Message == DuplicatedKeyError;
        return isRevoked ? new(GatewayFailure.Revoked, NoticeCode.LoginRevoked) : ConvertRefusal(answer.Message);
    }

    private static GatewayException ConvertFlood(RpcException answer)
    {
        int seconds = Math.Max(answer.X, 0);
        return new(GatewayFailure.Flood, NoticeCode.FloodWait)
        {
            Detail = seconds.ToString(CultureInfo.InvariantCulture),
            RetryAfter = TimeSpan.FromSeconds(seconds),
        };
    }

    // Помилки транспорту бібліотека теж загортає в RpcException, але з текстом із пробілами, а не з кодом Telegram.
    private static bool IsUnknownOutcome(RpcException answer) =>
        answer.Code is < 0 or >= ServerFailureCode || answer.Message.Contains(' ');

    private static GatewayException ConvertRefusal(string error)
    {
        return error switch
        {
            "PHONE_NUMBER_INVALID" => new(GatewayFailure.InvalidPhone, NoticeCode.PhoneInvalid),
            "PHONE_NUMBER_BANNED" => new(GatewayFailure.InvalidPhone, NoticeCode.PhoneBanned),
            "PHONE_NUMBER_UNOCCUPIED" => new(GatewayFailure.InvalidPhone, NoticeCode.PhoneUnregistered),
            "API_ID_INVALID" => new(GatewayFailure.Rejected, NoticeCode.KeyRefused),
            "PHONE_CODE_INVALID" => new(GatewayFailure.Rejected, NoticeCode.CodeWrong),
            "PHONE_CODE_EXPIRED" => new(GatewayFailure.Rejected, NoticeCode.CodeExpired),
            "PASSWORD_HASH_INVALID" => new(GatewayFailure.Rejected, NoticeCode.PasswordWrong),
            "CHAT_WRITE_FORBIDDEN" => new(GatewayFailure.Rejected, NoticeCode.WriteForbidden),
            "MESSAGE_TOO_LONG" => new(GatewayFailure.Rejected, NoticeCode.MessageTooLong),
            "CHANNEL_PRIVATE" or "CHANNEL_INVALID" or "CHAT_ID_INVALID" or "PEER_ID_INVALID" =>
                new(GatewayFailure.Rejected, NoticeCode.GroupUnavailable),
            "CHAT_ADMIN_REQUIRED" => new(GatewayFailure.Rejected, NoticeCode.RightsMissing),
            "CHANNELS_TOO_MUCH" => new(GatewayFailure.Rejected, NoticeCode.TooManyGroups),
            _ => new(GatewayFailure.Rejected, NoticeCode.TelegramRefused) { Detail = error },
        };
    }
}
