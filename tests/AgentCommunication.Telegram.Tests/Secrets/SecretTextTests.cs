using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Secrets;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets;

public sealed class SecretTextTests
{
    private const string Secret = "secret-value";

    [Fact(DisplayName = "Моделі межі не друкують ключа, номера телефону й QR-посилання")]
    public void ToString_WhenModelHasSecret()
    {
        StoredApiKey stored = new() { ApiId = ConnectionFixture.Key.ApiId, ApiHash = Secret };
        ConnectionPlan plan = new() { Key = ConnectionFixture.Key, Mode = ConnectionMode.PhoneLogin, Phone = Secret };
        StatusSnapshot snapshot = new() { State = ConnectionState.WaitingForQrScan, QrLoginUrl = Secret };

        string text = $"{stored} {plan} {snapshot}";

        Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
        Assert.DoesNotContain(ConnectionFixture.Key.ApiHash, text, StringComparison.Ordinal);
        Assert.DoesNotContain($"{ConnectionFixture.Key.ApiId}", text, StringComparison.Ordinal);
    }
}
