using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Одна спроба розшифрувати голосове засобами Telegram (X54).</summary>
internal sealed class VoiceTranscriber
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    private readonly LibraryCallRunner _calls;
    private readonly TranscriptInbox _inbox;
    private readonly TimeProvider _timeProvider;

    public VoiceTranscriber(LibraryCallRunner calls, TranscriptInbox inbox, TimeProvider timeProvider)
    {
        _calls = calls;
        _inbox = inbox;
        _timeProvider = timeProvider;
    }

    // Через LibraryCallRunner іде все очікування, а не лише запит: втрата з'єднання має завершити його помилкою.
    public ValueTask<string?> FindTranscriptAsync(
        VoiceQuery voice,
        Func<CancellationToken, Task<Messages_TranscribedAudio>> request,
        CancellationToken cancellationToken) =>
        _calls.RunAsync(() => WaitForTranscriptAsync(voice, request, cancellationToken), cancellationToken);

    private static bool IsRefusal(RpcException answer)
    {
        return answer.Message is "PREMIUM_ACCOUNT_REQUIRED"
            or "MSG_VOICE_TOO_LONG"
            or "MSG_VOICE_MISSING"
            or "TRANSCRIPTION_FAILED"
            or "MSG_ID_INVALID";
    }

    private static async ValueTask<string?> ReadTranscriptAsync(
        TranscriptWait wait,
        Func<CancellationToken, Task<Messages_TranscribedAudio>> request,
        CancellationToken cancellationToken)
    {
        Messages_TranscribedAudio answer = await request(cancellationToken).WaitAsync(cancellationToken);
        bool isPending = answer.flags.HasFlag(Messages_TranscribedAudio.Flags.pending);
        string? text = isPending
            ? await wait.ReadTextAsync(answer.transcription_id, cancellationToken)
            : answer.text;
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private async Task<string?> WaitForTranscriptAsync(
        VoiceQuery voice,
        Func<CancellationToken, Task<Messages_TranscribedAudio>> request,
        CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = new(TimeLimit, _timeProvider);
        using CancellationTokenSource linked =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        TranscriptWait wait = _inbox.OpenWait(voice);
        try
        {
            return await ReadTranscriptAsync(wait, request, linked.Token);
        }
        catch (RpcException answer) when (IsRefusal(answer))
        {
            return null;
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            _inbox.CloseWait(wait);
        }
    }
}
