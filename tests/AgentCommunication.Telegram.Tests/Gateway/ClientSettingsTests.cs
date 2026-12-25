using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class ClientSettingsTests
{
    [Theory(DisplayName = "Код і пароль бібліотека отримує від людини, а не з консолі")]
    [InlineData("verification_code", "Code")]
    [InlineData("password", "Password")]
    public void ReadSetting_WhenAnswerIsNeeded(string name, string expected)
    {
        ClientSettings settings = CreateSettings();

        string? answer = settings.ReadSetting(name);

        Assert.Equal(expected, answer);
    }

    [Fact(DisplayName = "Запит коду зупиняє відлік часу: далі вхід чекає на людину")]
    public async Task ReadSetting_WhenLoginIsWaiting()
    {
        InstantTimeProvider time = new();
        LibraryCallRunner calls = new(time);
        ClientSettings settings = CreateSettings(calls);

        settings.ReadSetting("verification_code");
        int result = await calls.RunLoginAsync(CompleteLaterAsync, CancellationToken.None);

        Assert.Equal(1, result);
        Assert.Empty(time.Pauses);
    }

    [Theory(DisplayName = "Те, чого людину не питають, — явна відмова: інакше бібліотека питала б у консолі")]
    [InlineData("phone_number", (int)GatewayFailure.Revoked)]
    [InlineData("email_verification_code", (int)GatewayFailure.Rejected)]
    [InlineData("first_name", (int)GatewayFailure.InvalidPhone)]
    public void ReadSetting_WhenAnswerIsImpossible(string name, int expectedFailure)
    {
        ClientSettings settings = CreateSettings();

        GatewayException exception = Assert.Throws<GatewayException>(() => settings.ReadSetting(name));

        Assert.Equal((GatewayFailure)expectedFailure, exception.Failure);
    }

    private static async Task<int> CompleteLaterAsync()
    {
        await Task.Yield();
        return 1;
    }

    private static ClientSettings CreateSettings() => CreateSettings(new(TimeProvider.System));

    private static ClientSettings CreateSettings(LibraryCallRunner calls)
    {
        GatewayRequest request = new()
        {
            Key = ConnectionFixture.Key,
            SavedSession = [],
            SaveSession = _ => { },
            RequestAnswer = kind => $"{kind}",
        };
        return new(request, calls);
    }
}
