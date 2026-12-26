namespace AgentCommunication.Telegram;

/// <summary>Зображення до надсилання; його вже перевірено за вмістом.</summary>
public sealed record class OutgoingImage
{
    public required ReadOnlyMemory<byte> Content { get; init; }
    /// <summary>Назва, яку побачить група: стала, без локального шляху чи назви файла людини.</summary>
    public required string FileName { get; init; }
    public required string MimeType { get; init; }
    /// <summary>Файлом, без стиснення.</summary>
    public required bool IsFile { get; init; }
}
