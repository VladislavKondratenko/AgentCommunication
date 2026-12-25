using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class LibraryFailureMapperTests
{
    [Theory(DisplayName = "Відмова Telegram однозначна лише тоді, коли сервер справді відмовив")]
    [InlineData(401, "AUTH_KEY_UNREGISTERED", (int)GatewayFailure.Revoked)]
    [InlineData(406, "AUTH_KEY_DUPLICATED", (int)GatewayFailure.Revoked)]
    [InlineData(400, "PHONE_NUMBER_INVALID", (int)GatewayFailure.InvalidPhone)]
    [InlineData(403, "CHAT_WRITE_FORBIDDEN", (int)GatewayFailure.Rejected)]
    [InlineData(500, "RANDOM_ID_DUPLICATE", (int)GatewayFailure.Unavailable)]
    [InlineData(-503, "Timeout", (int)GatewayFailure.Unavailable)]
    [InlineData(404, "Auth key not found", (int)GatewayFailure.Unavailable)]
    public void ConvertFailure_WhenTelegramAnswers(int code, string message, int expectedFailure)
    {
        RpcException answer = new(code, message);

        GatewayException converted = LibraryFailureMapper.ConvertFailure(answer);

        Assert.Equal((GatewayFailure)expectedFailure, converted.Failure);
        Assert.Null(converted.InnerException);
    }

    [Theory(DisplayName = "Причина відмови в перетворенні групи зрозуміла людині")]
    [InlineData(403, "CHAT_ADMIN_REQUIRED", (int)NoticeCode.RightsMissing)]
    [InlineData(400, "CHANNELS_TOO_MUCH", (int)NoticeCode.TooManyGroups)]
    [InlineData(400, "CHAT_ID_INVALID", (int)NoticeCode.GroupUnavailable)]
    public void ConvertFailure_WhenConversionIsRefused(int code, string message, int expectedNotice)
    {
        RpcException answer = new(code, message);

        GatewayException converted = LibraryFailureMapper.ConvertFailure(answer);

        Assert.Equal(GatewayFailure.Rejected, converted.Failure);
        Assert.Equal((NoticeCode)expectedNotice, converted.Notice.Code);
    }

    [Fact(DisplayName = "FLOOD_WAIT зберігає час очікування")]
    public void ConvertFailure_WhenFloodWait()
    {
        const int seconds = 340;
        RpcException answer = new(420, "FLOOD_WAIT_X", seconds);

        GatewayException converted = LibraryFailureMapper.ConvertFailure(answer);

        Assert.Equal(GatewayFailure.Flood, converted.Failure);
        Assert.Equal(seconds, converted.RetryAfter.TotalSeconds);
    }

    [Fact(DisplayName = "Обрив мережі — невідомий результат")]
    public void ConvertFailure_WhenNetworkFails()
    {
        IOException failure = new("connection reset");

        GatewayException converted = LibraryFailureMapper.ConvertFailure(failure);

        Assert.Equal(GatewayFailure.Unavailable, converted.Failure);
    }
}
