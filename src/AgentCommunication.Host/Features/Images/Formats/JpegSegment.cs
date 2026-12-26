namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Частина файла JPEG від однієї мітки до наступної.</summary>
internal sealed record class JpegSegment
{
    public required byte Marker { get; init; }
    /// <summary>Усе разом із міткою, а для мітки сканування — ще й зі стиснутими даними.</summary>
    public required ReadOnlyMemory<byte> Content { get; init; }
    /// <summary>Дані сегмента без мітки й довжини.</summary>
    public ReadOnlyMemory<byte> Payload { get; init; }
}
