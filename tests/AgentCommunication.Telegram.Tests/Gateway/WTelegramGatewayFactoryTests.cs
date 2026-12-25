using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

/// <summary>Справжній клієнт бібліотеки, але лише те, що він робить до з'єднання: мережі тут немає (T5).</summary>
public sealed class WTelegramGatewayFactoryTests
{
    private readonly WTelegramGatewayFactory _factory = new(Substitute.For<IGroupWhitelist>(), TimeProvider.System);

    [Fact(DisplayName = "Незавершений вхід не відновлюється й мережі не торкається")]
    public async Task ResumeLoginAsync_WhenSessionHasNoUser()
    {
        await using ITelegramGateway gateway = _factory.Create(BuildRequest([]));

        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(
            () => gateway.ResumeLoginAsync(CancellationToken.None).AsTask());

        Assert.Equal(GatewayFailure.Revoked, exception.Failure);
    }

    [Fact(DisplayName = "Пошкоджена сесія — своя помилка, а не виняток бібліотеки")]
    public void Create_WhenSessionIsDamaged()
    {
        byte[] damaged = new byte[64];

        GatewayException exception = Assert.Throws<GatewayException>(() => _factory.Create(BuildRequest(damaged)));

        Assert.Equal(NoticeCode.SessionUnreadable, exception.Notice.Code);
        Assert.Null(exception.InnerException);
    }

    private static GatewayRequest BuildRequest(byte[] savedSession)
    {
        return new()
        {
            Key = ConnectionFixture.Key,
            SavedSession = savedSession,
            SaveSession = _ => { },
            RequestAnswer = _ => throw new NotSupportedException(),
        };
    }
}
