using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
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

    [Theory(DisplayName = "До запитання додано підказку мовою утиліти, а вигляд тексту лишається на своєму місці (X63)")]
    [InlineData("uk", "👍 — так, 👎 — ні")]
    [InlineData("en", "👍 yes, 👎 no")]
    public async Task Send_WhenTextIsQuestion(string cultureName, string expectedHint)
    {
        const string expectedStyled = "вхід";
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        await SendAsync("Брати **вхід**?", isQuestion: true);
        CultureInfo.CurrentUICulture = previous;

        OutgoingMessage sent = Assert.Single(_sandbox.Group.Outgoing);
        MessageSpan span = Assert.Single(sent.Spans);
        string actualStyled = sent.Text.Substring(span.Offset, span.Length);
        Assert.Equal($"Брати вхід?\n\n{expectedHint}", sent.Text);
        Assert.Equal(expectedStyled, actualStyled);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private ValueTask SendAsync(string text)
    {
        return SendAsync(text, isQuestion: false);
    }

    private ValueTask SendAsync(string text, bool isQuestion)
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Питання");
        ReplyRequest request = new()
        {
            Session = HostSandbox.BuildSession(Chat),
            MessageId = target.Id,
            Text = text,
            IsQuestion = isQuestion,
        };
        return _sandbox.Agents.SendReplyAsync(request, _token);
    }
}
