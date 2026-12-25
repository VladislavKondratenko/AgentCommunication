using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Channel;

public sealed class DataFolderTests
{
    [Fact(DisplayName = "Без змінної середовища дані лежать у профілі користувача")]
    public void Resolve_WhenNotOverridden()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string expected = Path.Combine(profile, ".agentcomm");

        string folder = DataFolder.Resolve(overridePath: null);

        Assert.Equal(expected, folder);
    }

    [Fact(DisplayName = "Відносний шлях до теки даних відхиляється")]
    public void Resolve_WhenRelative()
    {
        DomainException exception = Assert.Throws<DomainException>(() => DataFolder.Resolve("data"));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
