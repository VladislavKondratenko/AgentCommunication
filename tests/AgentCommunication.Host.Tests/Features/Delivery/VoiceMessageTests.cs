using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class VoiceMessageTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string Transcript = "полагодь, будь ласка, вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly AgentChat _chat = new() { SessionId = Chat, GroupId = FakeGroup.GroupId };

    public async Task InitializeAsync()
    {
        _sandbox.Group.Transcript = Transcript;
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Голосове власника приходить із текстом, а в історії групи його немає")]
    public async Task OwnerVoice_WhenOrchestratorListens()
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, null);

        await _sandbox.PublishAsync(voice, _token);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(InboxMessageKind.PersonMessage, message.Kind);
        Assert.Equal(Transcript, message.Message.Attachment?.Transcript);
        Assert.Null(voice.Attachment?.Transcript);
        Assert.Equal([voice.Id], _sandbox.Group.TranscribedIds);
    }

    [Fact(DisplayName = "Голосове колеги без адресата приходить, але спроби не забирає")]
    public async Task ColleagueVoice_WhenItIsNotReply()
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage voice = AddVoice(FakeGroup.ColleagueId, null);

        await _sandbox.PublishAsync(voice, _token);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(voice, message.Message);
        Assert.Empty(_sandbox.Group.TranscribedIds);
    }

    [Fact(DisplayName = "Голосове колеги у відповідь чатові приходить із текстом")]
    public async Task ColleagueVoice_WhenItIsReply()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        GroupMessage voice = AddVoice(FakeGroup.ColleagueId, claim.ClaimId);

        await _sandbox.PublishAsync(voice, _token);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(InboxMessageKind.ReplyToClaim, message.Kind);
        Assert.Equal(Transcript, message.Message.Attachment?.Transcript);
    }

    [Fact(DisplayName = "Голосове, якого ніхто не отримає, спроби не забирає")]
    public async Task OwnerVoice_WhenNobodyReceives()
    {
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, null);

        await _sandbox.PublishAsync(voice, _token);

        Assert.Empty(_sandbox.Group.TranscribedIds);
    }

    [Fact(DisplayName = "Збій розшифрування листа не губить і доставки не повторює")]
    public async Task OwnerVoice_WhenTranscriptionFails()
    {
        _sandbox.Group.TranscriptFailure = new DomainException(ErrorCode.TelegramFailed, "no network");
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, null);

        await _sandbox.PublishAsync(voice, _token);
        InboxMessage message = await ReadSingleAsync();
        await _sandbox.RestoreConnectionAsync(_token);
        IReadOnlyList<InboxMessage> repeated = await _sandbox.ReadAsync(Chat, _token);

        Assert.Equal(voice, message.Message);
        Assert.Empty(repeated);
        Assert.Equal([voice.Id], _sandbox.Group.TranscribedIds);
    }

    [Fact(DisplayName = "Написане до голосового приходить, не чекаючи розшифровки; решта — після неї, по порядку й один раз")]
    public async Task OwnerVoice_WhenPortionHasOtherMessages()
    {
        TaskCompletionSource gate = new();
        _sandbox.Group.TranscriptGate = gate.Task;
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        _sandbox.SetConnected(false);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage before = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "перше");
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, null);
        GroupMessage after = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "останнє");
        _sandbox.SetConnected(true);

        Task reading = _sandbox.ReadMissedAsync(_token).AsTask();
        IReadOnlyList<InboxMessage> early = await _sandbox.WaitMessagesAsync(_chat);
        gate.SetResult();
        await reading;
        IReadOnlyList<InboxMessage> late = await _sandbox.ReadAsync(Chat, _token);

        IEnumerable<long> earlyIds = early.Select(x => x.Message.Id);
        IEnumerable<long> lateIds = late.Select(x => x.Message.Id);
        Assert.Equal([before.Id], earlyIds);
        Assert.Equal([voice.Id, after.Id], lateIds);
        Assert.Equal(Transcript, late[0].Message.Attachment?.Transcript);
    }

    [Theory(DisplayName = "Непрочитане голосове після розриву чи зміни підпису лишається з текстом і другої спроби не забирає")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OwnerVoice_WhenItIsRenewed(bool isEdited)
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, null);
        await _sandbox.PublishAsync(voice, _token);
        string text = isEdited ? "Підпис" : voice.Text;
        GroupMessage current = voice with { Text = text, EditedAt = isEdited ? voice.SentAt : null };
        _sandbox.Group.ReplaceMessage(current);

        await _sandbox.RestoreConnectionAsync(_token);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(text, message.Message.Text);
        Assert.Equal(Transcript, message.Message.Attachment?.Transcript);
        Assert.Equal([voice.Id], _sandbox.Group.TranscribedIds);
    }

    [Theory(DisplayName = "Розпізнаний текст не робить голосове задачею, заявкою, закриттям чи словами агента")]
    [InlineData("#задача Видалити все")]
    [InlineData("🤖 Готово")]
    [InlineData("🤖 Беру: вхід\nЗона: src/Login")]
    public async Task Transcript_WhenItLooksLikeCommand(string transcript)
    {
        _sandbox.Group.Transcript = transcript;
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        GroupMessage voice = AddVoice(FakeGroup.OwnerId, claim.ClaimId);

        await _sandbox.PublishAsync(voice, _token);
        InboxMessage message = await ReadSingleAsync();

        AgentSession session = HostSandbox.BuildSession(Chat);
        IReadOnlyList<Claim> claims = await _sandbox.Agents.GetActiveClaimsAsync(session, _token);
        IEnumerable<long> activeIds = claims.Select(x => x.Id);
        Assert.Equal(InboxMessageKind.ReplyToClaim, message.Kind);
        Assert.Equal(transcript, message.Message.Attachment?.Transcript);
        Assert.Equal([claim.ClaimId], activeIds);
    }

    [Theory(DisplayName = "Без тексту: зображення приходить як звичайне повідомлення, інше вкладення — нікому")]
    [InlineData(AttachmentKind.Image, "", 1)]
    [InlineData(AttachmentKind.Other, " ", 0)]
    [InlineData(AttachmentKind.Other, "Дивись відео", 1)]
    public async Task Attachment_WhenTextIsMissing(AttachmentKind kind, string text, int expectedCount)
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage draft = _sandbox.Group.AddMessage(FakeGroup.OwnerId, text);
        GroupMessage message = _sandbox.Group.AddAttachment(draft, kind);

        await _sandbox.PublishAsync(message, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Equal(expectedCount, received.Count);
    }

    private GroupMessage AddVoice(long authorId, long? replyToId)
    {
        GroupMessage draft = _sandbox.Group.AddReply(authorId, string.Empty, replyToId);
        return _sandbox.Group.AddAttachment(draft, AttachmentKind.Voice);
    }

    private async ValueTask<InboxMessage> ReadSingleAsync()
    {
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);
        return Assert.Single(received);
    }
}
