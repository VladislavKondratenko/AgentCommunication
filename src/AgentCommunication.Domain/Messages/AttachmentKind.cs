namespace AgentCommunication.Domain.Messages;

/// <summary>Що додано до повідомлення; завантажити можна зображення (X52) і файл (X59).</summary>
public enum AttachmentKind
{
    None = 0,
    Image = 1,
    Voice = 2,
    Other = 3,
    /// <summary>Звичайний файл: не стікер, не відео й не музика (X59).</summary>
    File = 4,
}
