using System.Buffers;
using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Прибирає з PNG зайві блоки: редактори схем кладуть туди повне джерело, генератори картинок — текст запиту (X53).</summary>
internal static class PngCleaner
{
    /// <summary>Складає файл лише з потрібних блоків; від EXIF лишається тільки поворот.</summary>
    public static ReadOnlyMemory<byte> BuildClean(IReadOnlyList<PngChunk> chunks)
    {
        ArrayBufferWriter<byte> writer = new();
        writer.Write(ImageFormats.PngSignature);
        foreach (PngChunk chunk in chunks.Where(x => PngChunkType.IsNeeded(x.Type)))
        {
            writer.Write(chunk.Content.Span);
            // Стандарт не дозволяє розривати блоки IDAT, а одразу після заголовка місце для EXIF є завжди.
            if (ReferenceEquals(chunk, chunks[0]) && FindRotation(chunks) is byte rotation)
            {
                WriteExif(writer, rotation);
            }
        }

        return writer.WrittenMemory;
    }

    private static byte? FindRotation(IReadOnlyList<PngChunk> chunks)
    {
        return chunks
            .Where(x => x.Type is PngChunkType.Exif)
            .Select(x => ExifOrientation.FindRotation(x.Payload.Span))
            .FirstOrDefault(x => x is not null);
    }

    private static void WriteExif(ArrayBufferWriter<byte> writer, byte rotation)
    {
        byte[] exif = ExifOrientation.BuildExif(rotation);
        byte[] checkedContent = [.. "eXIf"u8, .. exif];
        uint checksum = PngChecksum.ComputeChecksum(checkedContent);

        BinaryPrimitives.WriteInt32BigEndian(writer.GetSpan(sizeof(int)), exif.Length);
        writer.Advance(sizeof(int));
        writer.Write(checkedContent);
        BinaryPrimitives.WriteUInt32BigEndian(writer.GetSpan(sizeof(uint)), checksum);
        writer.Advance(sizeof(uint));
    }
}
