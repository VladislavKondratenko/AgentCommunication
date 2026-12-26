using System.Buffers;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Прибирає з WebP метадані й невідомі блоки; профіль кольору, прозорість і анімація лишаються (X53).</summary>
internal static class WebpCleaner
{
    private const int ExtendedLength = 10;
    private const int FrameHeaderLength = 16;
    private const byte ExifFlag = 0x08;
    private const byte XmpFlag = 0x04;
    private const byte MetadataFlags = ExifFlag | XmpFlag;

    /// <summary>Складає файл без метаданих; від EXIF лишається тільки поворот.</summary>
    public static ReadOnlyMemory<byte> BuildClean(IReadOnlyList<WebpChunk> chunks)
    {
        // Без розширеного заголовка EXIF у файлі не передбачено, і перегляд на нього не зважає.
        byte? rotation = chunks[0].Type is WebpChunkType.Extended ? FindRotation(chunks) : null;
        bool hasExif = rotation is not null;
        List<WebpChunk> kept = [];
        foreach (WebpChunk chunk in chunks.Where(x => IsNeeded(x.Type)))
        {
            WebpChunk clean = CleanChunk(chunk, hasExif);
            kept.Add(clean);
        }

        if (rotation is byte value)
        {
            WebpChunk exif = new() { Type = WebpChunkType.Exif, Payload = ExifOrientation.BuildExif(value) };
            kept.Add(exif);
        }

        return WebpWriter.BuildFile(kept);
    }

    private static byte? FindRotation(IReadOnlyList<WebpChunk> chunks)
    {
        return chunks
            .Where(x => x.Type is WebpChunkType.Exif)
            .Select(x => ExifOrientation.FindRotation(x.Payload.Span))
            .FirstOrDefault(x => x is not null);
    }

    private static bool IsNeeded(string type)
    {
        return type is WebpChunkType.Extended or WebpChunkType.ColorProfile or WebpChunkType.Animation or WebpChunkType.Frame
            || IsFramePart(type);
    }

    private static bool IsFramePart(string type)
    {
        return type is WebpChunkType.Alpha || WebpChunkType.IsBitmap(type);
    }

    private static WebpChunk CleanChunk(WebpChunk chunk, bool hasExif)
    {
        return chunk.Type switch
        {
            WebpChunkType.Extended => CleanExtended(chunk, hasExif),
            WebpChunkType.Frame => CleanFrame(chunk),
            _ => chunk,
        };
    }

    private static WebpChunk CleanExtended(WebpChunk chunk, bool hasExif)
    {
        if (chunk.Payload.Length != ExtendedLength)
        {
            throw DamagedImage.BuildException();
        }

        byte[] payload = chunk.Payload.ToArray();
        payload[0] = (byte)(payload[0] & ~MetadataFlags);
        payload[0] |= hasExif ? ExifFlag : (byte)0;
        return chunk with { Payload = payload };
    }

    // Стандарт дозволяє невідомі блоки й усередині кожного кадру анімації.
    private static WebpChunk CleanFrame(WebpChunk frame)
    {
        if (frame.Payload.Length < FrameHeaderLength)
        {
            throw DamagedImage.BuildException();
        }

        IReadOnlyList<WebpChunk> parts = WebpChunkReader.ReadChunks(frame.Payload[FrameHeaderLength..]);
        if (parts.Any(x => WebpChunkType.IsBitmap(x.Type)) is false)
        {
            throw DamagedImage.BuildException();
        }

        IEnumerable<WebpChunk> kept = parts.Where(x => IsFramePart(x.Type));
        ArrayBufferWriter<byte> writer = new();
        writer.Write(frame.Payload.Span[..FrameHeaderLength]);
        WebpWriter.WriteChunks(writer, kept);
        return frame with { Payload = writer.WrittenMemory };
    }
}
