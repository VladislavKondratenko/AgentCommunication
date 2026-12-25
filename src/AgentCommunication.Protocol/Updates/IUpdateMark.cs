namespace AgentCommunication.Protocol.Updates;

/// <summary>
/// Позначка «йде оновлення», спільна для всіх програм утиліти: поки вона діє, ніхто не запускає фоновий процес, бо
/// запущений не дав би замінити файли.
/// </summary>
public interface IUpdateMark
{
    /// <summary>Чи триває оновлення; стара позначка не діє, щоб невдале оновлення не лишило агентів без зв'язку.</summary>
    public bool IsActive { get; }

    public void Set();

    public void Clear();
}
