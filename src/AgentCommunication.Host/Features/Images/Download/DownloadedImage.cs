using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Зображення з групи, яке ще не записано в теку; формат визначено за вмістом.</summary>
internal sealed record class DownloadedImage
{
    public required ImageQuery Source { get; init; }
    public required ImageFormat Format { get; init; }
    public required ReadOnlyMemory<byte> Content { get; init; }
}
