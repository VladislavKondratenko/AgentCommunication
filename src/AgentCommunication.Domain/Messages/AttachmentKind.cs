namespace AgentCommunication.Domain.Messages;

/// <summary>Що додано до повідомлення; завантажити можна лише зображення (X52).</summary>
public enum AttachmentKind
{
    None = 0,
    Image = 1,
    Voice = 2,
    Other = 3,
}
