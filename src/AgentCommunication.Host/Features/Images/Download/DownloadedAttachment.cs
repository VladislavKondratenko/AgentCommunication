using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Вкладення з групи, яке ще не записано в теку.</summary>
internal sealed record class DownloadedAttachment
{
    public required AttachmentQuery Source { get; init; }
    /// <summary>Одне з <see cref="AttachmentExtensions"/>: назва, яку дав відправник, у шлях не потрапляє (A5).</summary>
    public required string Extension { get; init; }
    public required ReadOnlyMemory<byte> Content { get; init; }
}
