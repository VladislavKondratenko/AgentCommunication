using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Складає блоки WebP назад у файл із правильними розмірами.</summary>
internal static class WebpWriter
{
    private const int SizeOffset = 4;
    private const int SizeEnd = 8;

    public static ReadOnlyMemory<byte> BuildFile(IEnumerable<WebpChunk> chunks)
    {
        ArrayBufferWriter<byte> writer = new();
        writer.Write("RIFF\0\0\0\0WEBP"u8);
        WriteChunks(writer, chunks);

        byte[] file = writer.WrittenSpan.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(SizeOffset), file.Length - SizeEnd);
        return file;
    }

    public static void WriteChunks(ArrayBufferWriter<byte> writer, IEnumerable<WebpChunk> chunks)
    {
        foreach (WebpChunk chunk in chunks)
        {
            writer.Write(Encoding.Latin1.GetBytes(chunk.Type));
            BinaryPrimitives.WriteInt32LittleEndian(writer.GetSpan(sizeof(int)), chunk.Payload.Length);
            writer.Advance(sizeof(int));
            writer.Write(chunk.Payload.Span);
            if (int.IsOddInteger(chunk.Payload.Length))
            {
                writer.Write("\0"u8);
            }
        }
    }
}
