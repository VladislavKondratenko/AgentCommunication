using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Перший блок PNG: за стандартом це завжди IHDR із розмірами.</summary>
internal static class PngHeader
{
    private const int HeightOffset = 4;
    private const int PayloadLength = 13;

    /// <summary>Немає заголовка чи стиснутих даних або зайве в IEND — DomainException з InvalidInput.</summary>
    public static ImageSize ReadSize(IReadOnlyList<PngChunk> chunks)
    {
        PngChunk header = chunks[0];
        bool hasHeader = header.Type is PngChunkType.Header && header.Payload.Length == PayloadLength;
        bool hasData = chunks.Any(x => x.Type is PngChunkType.Data);
        if (hasHeader is false || hasData is false || chunks[^1].Payload.IsEmpty is false)
        {
            throw DamagedImage.BuildException();
        }

        uint width = BinaryPrimitives.ReadUInt32BigEndian(header.Payload.Span);
        uint height = BinaryPrimitives.ReadUInt32BigEndian(header.Payload.Span[HeightOffset..]);
        return ImageSize.BuildFromSides(width, height);
    }
}
