namespace AgentCommunication.Telegram;

/// <summary>Завантажене вкладення і редакція повідомлення, з якої його взято (X59).</summary>
public sealed record class AttachmentContent
{
    public required byte[] Content { get; init; }
    /// <summary>Прочитано разом із посиланням на вміст, тож новіша підміна сюди не потрапляє; null — не редаговано.</summary>
    public DateTimeOffset? EditedAt { get; init; }
}
