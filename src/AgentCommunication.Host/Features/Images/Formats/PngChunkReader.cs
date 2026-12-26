using System.Buffers.Binary;
using System.Text;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Ділить PNG, уже впізнаний за підписом, на блоки до IEND; дописане далі зображенням не є.</summary>
internal static class PngChunkReader
{
    private const int TypeOffset = 4;
    private const int PayloadOffset = 8;
    private const int ChecksumLength = 4;

    /// <summary>Файл, що не доходить до IEND або порушує будову, — DomainException з InvalidInput.</summary>
    public static IReadOnlyList<PngChunk> ReadChunks(ReadOnlyMemory<byte> image)
    {
        List<PngChunk> chunks = [];
        ReadOnlyMemory<byte> rest = image[ImageFormats.PngSignature.Length..];
        bool isEnd = false;
        while (isEnd is false)
        {
            PngChunk chunk = ReadChunk(rest);
            chunks.Add(chunk);
            rest = rest[chunk.Content.Length..];
            isEnd = chunk.Type is PngChunkType.End;
        }

        return chunks;
    }

    private static PngChunk ReadChunk(ReadOnlyMemory<byte> rest)
    {
        int availableLength = rest.Length - PayloadOffset - ChecksumLength;
        if (availableLength < 0)
        {
            throw DamagedImage.BuildException();
        }

        uint length = BinaryPrimitives.ReadUInt32BigEndian(rest.Span);
        if (length > availableLength)
        {
            throw DamagedImage.BuildException();
        }

        int payloadEnd = PayloadOffset + (int)length;
        int end = payloadEnd + ChecksumLength;
        return new()
        {
            Type = Encoding.Latin1.GetString(rest.Span[TypeOffset..PayloadOffset]),
            Content = rest[..end],
            Payload = rest[PayloadOffset..payloadEnd],
        };
    }
}
