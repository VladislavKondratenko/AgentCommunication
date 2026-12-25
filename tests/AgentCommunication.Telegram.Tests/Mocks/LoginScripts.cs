using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Типові ходи входу для підставного з'єднання.</summary>
internal static class LoginScripts
{
    public const string FirstUrl = "tg://login?token=first";

    public static Task<TelegramAccount> PublishFirstCodeAsync(
        Action<string> publishUrl, CancellationToken cancellationToken)
    {
        publishUrl(FirstUrl);
        return FakeGateway.WaitForeverAsync(publishUrl, cancellationToken);
    }

    // Бібліотека питає з окремого потоку й блокує його — тут так само.
    public static Task<TelegramAccount> CheckAnswersAsync(
        GatewayRequest request, params (LoginAnswerKind Kind, string Value)[] expectedAnswers)
    {
        return Task.Run(() =>
        {
            foreach ((LoginAnswerKind kind, string value) in expectedAnswers)
            {
                string answer = request.RequestAnswer(kind);
                Assert.Equal(value, answer);
            }

            return FakeGateway.Account;
        });
    }
}
