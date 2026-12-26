using AgentCommunication.Telegram.Notices;
using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Слухає події клієнта. Чужі чати відкидає, не читаючи вмісту (A13).</summary>
internal sealed class SignalListener
{
    private const int KeepAlivesPerCheck = 5;

    private readonly IGroupWhitelist _whitelist;
    private readonly SignalQueue _signals;
    private readonly TranscriptInbox _transcripts;
    private readonly LibraryCallRunner _calls;
    private int _keepAliveCount;

    public SignalListener(
        IGroupWhitelist whitelist, SignalQueue signals, TranscriptInbox transcripts, LibraryCallRunner calls)
    {
        _whitelist = whitelist;
        _signals = signals;
        _transcripts = transcripts;
        _calls = calls;
    }

    public void StartListening(Client client)
    {
        client.OnUpdates += AcceptUpdates;
        // Власні повідомлення теж зсувають позицію групи: без них наступне чуже виглядало б як розрив.
        client.OnOwnUpdates += AcceptUpdates;
        client.OnOther += AcceptNotice;
    }

    public Task AcceptUpdates(UpdatesBase updates)
    {
        foreach (Update update in updates.UpdateList.Where(IsGroupUpdate))
        {
            AcceptGroupUpdate(update, updates);
        }

        foreach (UpdateTranscribedAudio update in updates.UpdateList.OfType<UpdateTranscribedAudio>())
        {
            AcceptTranscript(update);
        }

        return Task.CompletedTask;
    }

    public Task AcceptNotice(IObject notice)
    {
        if (notice is ReactorError)
        {
            GatewayException reason = new(GatewayFailure.Unavailable, NoticeCode.ConnectionLost);
            _signals.CloseWith(reason);
            _calls.StopCalls();
        }
        else if (notice is Updates_State or NewSessionCreated || IsCheckTime(notice))
        {
            GatewaySignal signal = new() { Kind = GatewaySignalKind.AllOutdated };
            _signals.AddSignal(signal);
        }

        return Task.CompletedTask;
    }

    private static bool IsGroupUpdate(Update? update) =>
        update is UpdateNewChannelMessage or UpdateEditChannelMessage or UpdateDeleteChannelMessages or UpdateChannelTooLong;

    // Час від часу звіряємося самі: Telegram не обіцяє доставити кожне оновлення.
    private bool IsCheckTime(IObject notice)
    {
        if (notice is not Pong)
        {
            return false;
        }

        _keepAliveCount++;
        return _keepAliveCount % KeepAlivesPerCheck == 0;
    }

    private void AcceptGroupUpdate(Update update, UpdatesBase updates)
    {
        (long channelId, int position, int step) = update.GetMBox();
        long groupId = GroupIdFormat.FormatSupergroupId(channelId);
        if (_whitelist.IsAllowed(groupId) is false)
        {
            return;
        }

        GatewaySignal signal = new()
        {
            Kind = update is UpdateChannelTooLong ? GatewaySignalKind.GroupOutdated : GatewaySignalKind.Changed,
            GroupId = groupId,
            Position = position,
            PositionStep = step,
            Events = GroupEventReader.ReadEvents(update, updates),
        };
        _signals.AddSignal(signal);
    }

    private void AcceptTranscript(UpdateTranscribedAudio update)
    {
        long groupId = GroupMessageBuilder.ComputePeerId(update.peer);
        bool isPartial = update.flags.HasFlag(UpdateTranscribedAudio.Flags.pending);
        if (_whitelist.IsAllowed(groupId) is false || isPartial)
        {
            return;
        }

        VoiceQuery voice = new() { GroupId = groupId, MessageId = update.msg_id };
        TranscriptUpdate transcript = new()
        {
            Voice = voice,
            TranscriptionId = update.transcription_id,
            Text = update.text,
        };
        _transcripts.AddUpdate(transcript);
    }
}
