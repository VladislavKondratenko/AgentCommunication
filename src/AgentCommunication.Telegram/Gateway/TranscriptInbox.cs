namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Розшифровки, на які хтось чекає; решта зникає одразу. Очікування відкривають до запиту: готовий текст може
/// прийти раніше за відповідь на нього.
/// </summary>
internal sealed class TranscriptInbox
{
    private readonly Lock _waitsLock = new();
    private readonly List<TranscriptWait> _waits = [];

    public TranscriptWait OpenWait(VoiceQuery voice)
    {
        TranscriptWait wait = new(voice);
        lock (_waitsLock)
        {
            _waits.Add(wait);
        }

        return wait;
    }

    public void CloseWait(TranscriptWait wait)
    {
        lock (_waitsLock)
        {
            _waits.Remove(wait);
        }
    }

    public void AddUpdate(TranscriptUpdate update)
    {
        lock (_waitsLock)
        {
            foreach (TranscriptWait wait in _waits.Where(x => x.Voice == update.Voice))
            {
                wait.AddUpdate(update);
            }
        }
    }
}
