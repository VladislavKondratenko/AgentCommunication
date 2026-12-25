using AgentCommunication.Domain.Connection;
using Xunit;

namespace AgentCommunication.Domain.Tests.Connection;

public sealed class SecretTextTests
{
    private const string Secret = "secret-value";
    private const int ApiId = 1234567;

    [Fact(DisplayName = "Моделі входу не друкують ключа, відповіді людини й QR-посилання")]
    public void ToString_WhenModelHasSecret()
    {
        ApiKey key = new() { ApiId = ApiId, ApiHash = Secret };
        LoginAnswer answer = new() { Kind = LoginAnswerKind.Password, Value = Secret };
        ConnectionStatus status = new() { State = ConnectionState.WaitingForQrScan, QrLoginUrl = Secret };

        string text = $"{key} {answer} {status}";

        Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
        Assert.DoesNotContain($"{ApiId}", text, StringComparison.Ordinal);
    }
}
