using System.Buffers.Binary;
using System.Text;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Ділить WebP на блоки в межах розміру з RIFF; дописане далі зображенням не є.</summary>
internal static class WebpChunkReader
{
    private const int SizeOffset = 4;
    private const int SizeEnd = 8;
    private const int ChunksOffset = 12;
    private const int PayloadOffset = 8;

    /// <summary>Файл, коротший за свій розмір, або з порушеною будовою — DomainException з InvalidInput.</summary>
    public static IReadOnlyList<WebpChunk> ReadFile(ReadOnlyMemory<byte> image)
    {
        if (image.Length < ChunksOffset)
        {
            throw DamagedImage.BuildException();
        }

        long end = SizeEnd + (long)BinaryPrimitives.ReadUInt32LittleEndian(image.Span[SizeOffset..]);
        if (end < ChunksOffset || end > image.Length)
        {
            throw DamagedImage.BuildException();
        }

        IReadOnlyList<WebpChunk> chunks = ReadChunks(image[ChunksOffset..(int)end]);
        bool isKnownStart = chunks.Count > 0
            && (chunks[0].Type is WebpChunkType.Extended || WebpChunkType.IsBitmap(chunks[0].Type));
        bool hasImage = chunks.Any(x => x.Type is WebpChunkType.Frame || WebpChunkType.IsBitmap(x.Type));
        return isKnownStart && hasImage ? chunks : throw DamagedImage.BuildException();
    }

    /// <summary>Блоки, що йдуть підряд: у файлі або всередині кадру анімації.</summary>
    public static IReadOnlyList<WebpChunk> ReadChunks(ReadOnlyMemory<byte> content)
    {
        List<WebpChunk> chunks = [];
        ReadOnlyMemory<byte> rest = content;
        while (rest.IsEmpty is false)
        {
            WebpChunk chunk = ReadChunk(rest);
            chunks.Add(chunk);

            // Блок непарної довжини доповнюється байтом, але за останнім блоком деякі програми його не пишуть.
            int paddedLength = chunk.Payload.Length + (chunk.Payload.Length % 2);
            int end = Math.Min(PayloadOffset + paddedLength, rest.Length);
            rest = rest[end..];
        }

        return chunks;
    }

    private static WebpChunk ReadChunk(ReadOnlyMemory<byte> rest)
    {
        if (rest.Length < PayloadOffset)
        {
            throw DamagedImage.BuildException();
        }

        uint length = BinaryPrimitives.ReadUInt32LittleEndian(rest.Span[SizeOffset..]);
        if (length > rest.Length - PayloadOffset)
        {
            throw DamagedImage.BuildException();
        }

        return new()
        {
            Type = Encoding.Latin1.GetString(rest.Span[..SizeOffset]),
            Payload = rest.Slice(PayloadOffset, (int)length),
        };
    }
}
