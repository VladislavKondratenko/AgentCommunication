using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Звідки завантажити перевірене зображення.</summary>
internal sealed record class ImageSource
{
    public required InputFileLocationBase Location { get; init; }
    public required int DataCenterId { get; init; }
    /// <summary>Заявлений розмір; справжній перевіряє <see cref="ImageBuffer"/>.</summary>
    public required long SizeBytes { get; init; }
}
