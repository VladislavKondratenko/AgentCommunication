namespace AgentCommunication.Protocol.Agents;

/// <summary>Файл із групи, завантажений для агента (X59).</summary>
public sealed record class DownloadedFile
{
    /// <summary>Повний шлях до тимчасового файла: згодом його буде стерто (X52).</summary>
    public required string Path { get; init; }
    /// <summary>
    /// Коли востаннє змінили повідомлення, з якого взято саме цей вміст; null — не змінювали. За цим часом агент бачить, що
    /// файл могли підмінити вже після згоди власника.
    /// </summary>
    public DateTimeOffset? EditedAt { get; init; }
}
