using System.Buffers.Binary;
using System.Text;

namespace AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;

/// <summary>Найменший WebP, складений у коді: будова справжня, а пікселів немає.</summary>
internal static class WebpExample
{
    /// <summary>Непарна довжина: блок із нею доповнюється байтом.</summary>
    public static readonly byte[] Bitmap = [0x2F, 0x11, 0x22];

    public static byte[] BuildFile(params IEnumerable<byte[]> chunks)
    {
        byte[] content = [.. "WEBP"u8, .. chunks.SelectMany(x => x)];
        return [.. "RIFF"u8, .. BuildLength(content.Length), .. content];
    }

    public static byte[] BuildChunk(string type, ReadOnlySpan<byte> payload)
    {
        byte[] padding = new byte[payload.Length % 2];
        return [.. Encoding.ASCII.GetBytes(type), .. BuildLength(payload.Length), .. payload, .. padding];
    }

    public static byte[] BuildExtended(byte flags)
    {
        return BuildChunk("VP8X", [flags, 0, 0, 0, 99, 0, 0, 99, 0, 0]);
    }

    /// <summary>Кадр анімації: заголовок на 16 байтів і подані блоки.</summary>
    public static byte[] BuildFrame(params IEnumerable<byte[]> parts)
    {
        byte[] header = new byte[16];
        byte[] payload = [.. header, .. parts.SelectMany(x => x)];
        return BuildChunk("ANMF", payload);
    }

    private static byte[] BuildLength(int length)
    {
        byte[] content = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(content, length);
        return content;
    }
}
