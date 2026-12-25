using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Reply;

public sealed class ReplySenderTests : IDisposable
{
    private const string Chat = "chat-1";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Theory(DisplayName = "Відповідь, яку група прочитала б як закриття, відхиляється, навіть із власною позначкою")]
    [InlineData("Готово")]
    [InlineData(" знято. ")]
    [InlineData("🤖 Готово!")]
    [InlineData("**Готово**")]
    public async Task Send_WhenTextIsClosing(string text)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(text).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Claims_ReplyIsClosing, exception.Message);
        Assert.Equal(0, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Відповідь, яку група прочитала б як заявку, відхиляється")]
    public async Task Send_WhenTextIsClaim()
    {
        const string text = "Беру: вхід\nЗона: src/Login";

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(text).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Claims_ReplyIsClaim, exception.Message);
        Assert.Equal(0, _sandbox.Group.SentCount);
    }

    [Theory(DisplayName = "Звичайна відповідь надсилається, навіть якщо починається словом закриття")]
    [InlineData("Готово\nале тести ще падають")]
    [InlineData("Беру: твою частину теж")]
    public async Task Send_WhenTextIsPlain(string text)
    {
        await SendAsync(text);

        Assert.Equal(1, _sandbox.Group.SentCount);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private ValueTask SendAsync(string text)
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Питання");
        ReplyRequest request = new()
        {
            Session = HostSandbox.BuildSession(Chat),
            MessageId = target.Id,
            Text = text,
        };
        return _sandbox.Agents.SendReplyAsync(request, _token);
    }
}
