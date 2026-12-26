using System.Collections.Concurrent;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Routing;

internal sealed class VoiceTranscriber : IVoiceTranscriber
{
    private const int MaximumParallelCount = 3;

    // X54. На всю порцію: доки вона триває, наступні повідомлення групи чекають.
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    private readonly IGroupMessenger _messenger;
    private readonly ISentMessageLog _sentMessages;
    private readonly IChatInbox _inbox;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<VoiceTranscriber> _logger;

    public VoiceTranscriber(
        IGroupMessenger messenger,
        ISentMessageLog sentMessages,
        IChatInbox inbox,
        TimeProvider timeProvider,
        ILogger<VoiceTranscriber> logger)
    {
        _messenger = messenger;
        _sentMessages = sentMessages;
        _inbox = inbox;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public IReadOnlyList<GroupMessage> FindVoices(LetterBatch batch)
    {
        IReadOnlyList<Letter> voices = [.. batch.Letters.Where(IsForOwner)];
        if (voices.Count == 0)
        {
            return [];
        }

        // Після кожного розриву історія приходить уся: без цього старі голосові щоразу забирали б спроби.
        IReadOnlySet<long> newIds = _inbox.FindNewMessageIds(batch);
        return
        [
            .. voices
                .Select(x => x.Content.Message)
                .Where(x => newIds.Contains(x.Id))
                .DistinctBy(x => x.Id)
                .OrderBy(x => x.Id),
        ];
    }

    public async ValueTask<LetterBatch> FillTranscriptsAsync(
        LetterBatch batch, IReadOnlyList<GroupMessage> voices, CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = new(TimeLimit, _timeProvider);
        using CancellationTokenSource linked =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        CancellationToken limitToken = linked.Token;
        ParallelOptions options = new()
        {
            MaxDegreeOfParallelism = MaximumParallelCount,
            CancellationToken = cancellationToken,
        };

        ConcurrentDictionary<long, string?> transcripts = [];
        await Parallel.ForEachAsync(voices, options, async (voice, stoppingToken) =>
        {
            transcripts[voice.Id] = await TryFindTranscriptAsync(voice, limitToken, stoppingToken);
        });

        return batch with { Letters = [.. batch.Letters.Select(x => FillTranscript(x, transcripts))] };
    }

    private bool IsForOwner(Letter letter)
    {
        GroupMessage message = letter.Content.Message;
        if (message.Attachment is not { Kind: AttachmentKind.Voice })
        {
            return false;
        }

        return letter.Content.IsFromOwner
            || (message.ReplyToId is long targetId && _sentMessages.FindMessage(message.GroupId, targetId) is not null);
    }

    private static Letter FillTranscript(Letter letter, IReadOnlyDictionary<long, string?> transcripts)
    {
        return transcripts.GetValueOrDefault(letter.Content.Message.Id) is string transcript
            ? LetterTranscript.ReplaceText(letter, transcript)
            : letter;
    }

    // Лист без тексту кращий за загублений чи відкладений, тож ні збій розшифрування, ні межа часу доставки не зупиняє.
    private async ValueTask<string?> TryFindTranscriptAsync(
        GroupMessage message, CancellationToken limitToken, CancellationToken cancellationToken)
    {
        VoiceQuery voice = new() { GroupId = message.GroupId, MessageId = message.Id };
        try
        {
            // Черга могла дійти вже після межі: спроб обмаль, тож марної не робимо.
            limitToken.ThrowIfCancellationRequested();
            string? transcript = await _messenger.FindTranscriptAsync(voice, limitToken);
            return string.IsNullOrWhiteSpace(transcript) ? null : transcript;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogWarning(exception, "Голосове {MessageId} не розшифровано", message.Id);
            return null;
        }
    }
}
