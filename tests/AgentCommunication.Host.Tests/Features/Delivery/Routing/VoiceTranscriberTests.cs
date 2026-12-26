using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Routing;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Routing;

public sealed class VoiceTranscriberTests
{
    private const int VoiceCount = 5;
    private const int ParallelCount = 3;
    private const string Transcript = "текст";

    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new();
    private readonly IGroupMessenger _messenger = Substitute.For<IGroupMessenger>();
    private readonly SemaphoreSlim _started = new(0);
    private readonly SemaphoreSlim _permits = new(0);
    private readonly VoiceTranscriber _transcriber;

    private int _startedCount;

    public VoiceTranscriberTests()
    {
        _messenger.FindTranscriptAsync(Arg.Any<VoiceQuery>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitTranscriptAsync(call.Arg<CancellationToken>()));
        _transcriber = new(
            _messenger,
            Substitute.For<ISentMessageLog>(),
            Substitute.For<IChatInbox>(),
            _time,
            NullLogger<VoiceTranscriber>.Instance);
    }

    [Fact(DisplayName = "Голосові розшифровуються паралельно, але не більше трьох одразу; порядок листів той самий")]
    public async Task FillTranscripts_WhenVoicesAreMany()
    {
        LetterBatch batch = BuildBatch();

        Task<LetterBatch> filling = StartFilling(batch);
        await WaitStartedAsync(ParallelCount);
        int initialCount = Volatile.Read(ref _startedCount);
        _permits.Release(VoiceCount);
        LetterBatch filled = await filling.WaitAsync(Timeout);

        IEnumerable<long> expectedIds = batch.Source.Messages.Select(x => x.Id);
        IEnumerable<long> actualIds = filled.Letters.Select(x => x.Content.Message.Id);
        Assert.Equal(ParallelCount, initialCount);
        Assert.Equal(expectedIds, actualIds);
        Assert.All(filled.Letters, x => Assert.Equal(Transcript, x.Content.Message.Attachment?.Transcript));
    }

    [Fact(DisplayName = "Межа 30 секунд одна на всю порцію: що не встигло — без тексту, а марних спроб немає")]
    public async Task FillTranscripts_WhenTimeIsOver()
    {
        LetterBatch batch = BuildBatch();

        Task<LetterBatch> filling = StartFilling(batch);
        await WaitStartedAsync(ParallelCount);
        _permits.Release();
        await WaitStartedAsync(1);
        _time.Advance(TimeLimit);
        LetterBatch filled = await filling.WaitAsync(Timeout);

        int filledCount = filled.Letters.Count(x => x.Content.Message.Attachment?.Transcript is not null);
        Assert.Equal(VoiceCount, filled.Letters.Count);
        Assert.Equal(1, filledCount);
        Assert.Equal(ParallelCount + 1, _startedCount);
    }

    private static LetterBatch BuildBatch()
    {
        FakeGroup group = new(TimeProvider.System);
        IReadOnlyList<GroupMessage> voices =
        [
            .. Enumerable.Range(0, VoiceCount)
                .Select(_ => group.AddMessage(FakeGroup.OwnerId, string.Empty))
                .Select(x => group.AddAttachment(x, AttachmentKind.Voice)),
        ];
        MessageBatch source = new()
        {
            GroupId = FakeGroup.GroupId,
            Kind = MessageBatchKind.History,
            Messages = voices,
        };
        return new() { Source = source, Letters = [.. voices.Select(BuildLetter)] };
    }

    private static Letter BuildLetter(GroupMessage message)
    {
        InboxMessage content = new() { Kind = InboxMessageKind.PersonMessage, Message = message, IsFromOwner = true };
        return new() { GroupId = message.GroupId, Content = content };
    }

    private Task<LetterBatch> StartFilling(LetterBatch batch)
    {
        return _transcriber.FillTranscriptsAsync(batch, batch.Source.Messages, CancellationToken.None).AsTask();
    }

    private async ValueTask WaitStartedAsync(int count)
    {
        for (int index = 0; index < count; index++)
        {
            bool isStarted = await _started.WaitAsync(Timeout);
            Assert.True(isStarted);
        }
    }

    private async ValueTask<string?> WaitTranscriptAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _startedCount);
        _started.Release();
        await _permits.WaitAsync(cancellationToken);
        return Transcript;
    }
}
