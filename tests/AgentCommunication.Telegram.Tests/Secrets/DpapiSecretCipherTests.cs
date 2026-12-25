using System.Runtime.Versioning;
using System.Text;
using AgentCommunication.Telegram.Secrets;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets;

[SupportedOSPlatform("windows")]
public sealed class DpapiSecretCipherTests
{
    [WindowsFact(DisplayName = "DPAPI: зашифроване читається назад, а самого тексту в ньому немає")]
    public void Decode_WhenEncodedByUser()
    {
        const string text = "session-secret-content";
        byte[] secret = Encoding.UTF8.GetBytes(text);
        DpapiSecretCipher cipher = new();

        byte[] encoded = cipher.Encode(secret);
        byte[] decoded = cipher.Decode(encoded);

        string encodedText = Encoding.UTF8.GetString(encoded);
        Assert.Equal(secret, decoded);
        Assert.DoesNotContain(text, encodedText, StringComparison.Ordinal);
    }
}
