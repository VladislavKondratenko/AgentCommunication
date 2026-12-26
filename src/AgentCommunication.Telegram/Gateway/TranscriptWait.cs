using System.Threading.Channels;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Одне очікування розшифровки: збирає все про своє голосове, бо номер розшифровки спершу невідомий.</summary>
internal sealed class TranscriptWait
{
    private readonly Channel<TranscriptUpdate> _updates = Channel.CreateUnbounded<TranscriptUpdate>();

    public TranscriptWait(VoiceQuery voice)
    {
        Voice = voice;
    }

    public VoiceQuery Voice { get; }

    public void AddUpdate(TranscriptUpdate update)
    {
        _updates.Writer.TryWrite(update);
    }

    public async ValueTask<string?> ReadTextAsync(long transcriptionId, CancellationToken cancellationToken)
    {
        TranscriptUpdate update;
        do
        {
            update = await _updates.Reader.ReadAsync(cancellationToken);
        }
        while (update.TranscriptionId != transcriptionId);

        return update.Text;
    }
}
