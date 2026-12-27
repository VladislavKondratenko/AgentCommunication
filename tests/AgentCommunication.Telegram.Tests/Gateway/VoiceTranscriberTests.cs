using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class VoiceTranscriberTests
{
    private const long TranscriptionId = 900;
    private const long OtherTranscriptionId = 901;
    private const long ForeignChannelId = 99;
    private const string ReadyText = "готовий текст";
    private const string PartialText = "готовий";

    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);
    // Лише щоб зламаний код давав червоний тест, а не завислий.
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);
    private static readonly VoiceQuery Voice = new()
    {
        GroupId = MediaSamples.GroupId,
        MessageId = MediaSamples.MessageId,
    };

    private readonly ManualTimeProvider _time = new();
    private readonly TaskCompletionSource<Messages_TranscribedAudio> _answer = new();
    private readonly LibraryCallRunner _calls;
    private readonly SignalListener _listener;
    private readonly VoiceTranscriber _transcriber;
    private int _requestCount;

    public VoiceTranscriberTests()
    {
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(MediaSamples.GroupId).Returns(true);
        TranscriptInbox inbox = new();
        _calls = new(_time);
        _listener = new(whitelist, new SignalQueue(), inbox, _calls, OwnerSamples.BuildOwner);
        _transcriber = new(_calls, inbox, _time);
    }

    [Theory(DisplayName = "Готова відповідь повертається одразу, а порожня означає «не розшифровано»")]
    [InlineData(ReadyText, ReadyText)]
    [InlineData("  ", null)]
    [InlineData("", null)]
    public async Task FindTranscriptAsync_WhenAnswerIsReady(string text, string? expected)
    {
        _answer.SetResult(BuildAnswer(text, isPending: false));

        string? transcript = await StartAsync();

        Assert.Equal(expected, transcript);
    }

    [Fact(DisplayName = "Відповідь «ще триває»: повертається текст з оновлення, а не частковий")]
    public async Task FindTranscriptAsync_WhenUpdateComesAfterAnswer()
    {
        Task<string?> waiting = StartAsync();
        _answer.SetResult(BuildAnswer(PartialText, isPending: true));

        await AcceptAsync(BuildUpdate(PartialText, isPending: true));
        await AcceptAsync(BuildUpdate(ReadyText, isPending: false));

        string? transcript = await waiting;
        Assert.Equal(ReadyText, transcript);
    }

    [Fact(DisplayName = "Оновлення прийшло раніше за відповідь на запит: текст не губиться")]
    public async Task FindTranscriptAsync_WhenUpdateComesBeforeAnswer()
    {
        Task<string?> waiting = StartAsync();
        await AcceptAsync(BuildUpdate(ReadyText, isPending: false));

        _answer.SetResult(BuildAnswer(PartialText, isPending: true));

        string? transcript = await waiting;
        Assert.Equal(ReadyText, transcript);
    }

    [Fact(DisplayName = "Чужа група, інше голосове й інша розшифровка не підходять: по 30 секундах тексту немає")]
    public async Task FindTranscriptAsync_WhenUpdatesAreForeign()
    {
        UpdateTranscribedAudio foreignGroup = BuildUpdate(ReadyText, isPending: false);
        foreignGroup.peer = new PeerChannel { channel_id = ForeignChannelId };
        UpdateTranscribedAudio otherVoice = BuildUpdate(ReadyText, isPending: false);
        otherVoice.msg_id = MediaSamples.MessageId + 1;
        UpdateTranscribedAudio otherTranscription = BuildUpdate(ReadyText, isPending: false);
        otherTranscription.transcription_id = OtherTranscriptionId;
        Task<string?> waiting = StartAsync();
        _answer.SetResult(BuildAnswer(PartialText, isPending: true));

        await AcceptAsync(foreignGroup);
        await AcceptAsync(otherVoice);
        await AcceptAsync(otherTranscription);
        _time.Advance(TimeLimit);

        string? transcript = await waiting;
        Assert.Null(transcript);
    }

    [Fact(DisplayName = "Telegram не відповів на сам запит: по 30 секундах тексту немає, повтору теж")]
    public async Task FindTranscriptAsync_WhenAnswerIsMissing()
    {
        Task<string?> waiting = StartAsync();
        bool wasFinished = waiting.IsCompleted;

        _time.Advance(TimeLimit);

        string? transcript = await waiting;
        Assert.False(wasFinished);
        Assert.Null(transcript);
        Assert.Equal(1, _requestCount);
    }

    [Theory(DisplayName = "Відмова розшифрувати — не помилка, і запит не повторюється")]
    [InlineData(403, "PREMIUM_ACCOUNT_REQUIRED")]
    [InlineData(400, "MSG_VOICE_TOO_LONG")]
    [InlineData(400, "MSG_VOICE_MISSING")]
    [InlineData(400, "TRANSCRIPTION_FAILED")]
    [InlineData(400, "MSG_ID_INVALID")]
    public async Task FindTranscriptAsync_WhenTelegramRefuses(int code, string message)
    {
        RpcException refusal = new(code, message);
        _answer.SetException(refusal);

        string? transcript = await StartAsync();

        Assert.Null(transcript);
        Assert.Equal(1, _requestCount);
    }

    [Fact(DisplayName = "З'єднання втрачено під час очікування: помилка, а не «не розшифровано»")]
    public async Task FindTranscriptAsync_WhenConnectionIsLost()
    {
        Task<string?> waiting = StartAsync();
        _answer.SetResult(BuildAnswer(PartialText, isPending: true));

        await _listener.AcceptNotice(new ReactorError());

        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(() => waiting);
        Assert.Equal(GatewayFailure.Unavailable, exception.Failure);
    }

    [Fact(DisplayName = "Скасування тим, хто питав, — скасування")]
    public async Task FindTranscriptAsync_WhenCancelled()
    {
        using CancellationTokenSource cancellation = new();
        Task<string?> waiting = _transcriber.FindTranscriptAsync(Voice, RequestAsync, cancellation.Token).AsTask();

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(WaitLimit));
    }

    private static Messages_TranscribedAudio BuildAnswer(string text, bool isPending)
    {
        return new()
        {
            transcription_id = TranscriptionId,
            text = text,
            flags = isPending ? Messages_TranscribedAudio.Flags.pending : 0,
        };
    }

    private static UpdateTranscribedAudio BuildUpdate(string text, bool isPending)
    {
        return new()
        {
            peer = new PeerChannel { channel_id = MediaSamples.ChannelId },
            msg_id = MediaSamples.MessageId,
            transcription_id = TranscriptionId,
            text = text,
            flags = isPending ? UpdateTranscribedAudio.Flags.pending : 0,
        };
    }

    private Task AcceptAsync(UpdateTranscribedAudio update)
    {
        Updates updates = new() { updates = [update], users = [], chats = [] };
        return _listener.AcceptUpdates(updates);
    }

    private Task<string?> StartAsync()
    {
        ValueTask<string?> waiting = _transcriber.FindTranscriptAsync(Voice, RequestAsync, CancellationToken.None);
        return waiting.AsTask().WaitAsync(WaitLimit);
    }

    private Task<Messages_TranscribedAudio> RequestAsync(CancellationToken cancellationToken)
    {
        _requestCount++;
        return _answer.Task;
    }
}
