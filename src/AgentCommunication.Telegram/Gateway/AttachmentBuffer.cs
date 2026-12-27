using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Приймає байти вкладення й обриває завантаження понад межу: заявлений розмір пише відправник, тож він може брехати.
/// </summary>
internal sealed class AttachmentBuffer : MemoryStream
{
    private readonly AttachmentKind _kind;

    public AttachmentBuffer(AttachmentKind kind)
    {
        _kind = kind;
    }

    // Решта способів запису базового класу для похідного зводиться до цього методу.
    public override void Write(byte[] buffer, int offset, int count)
    {
        if (Position + count > AttachmentLimits.MaximumBytes)
        {
            throw AttachmentErrors.BuildTooLarge(_kind);
        }

        base.Write(buffer, offset, count);
    }
}
