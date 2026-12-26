using System.Buffers.Binary;
using System.Text;
using AgentCommunication.Host.Features.Images.Formats;

namespace AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;

/// <summary>Найменший PNG, складений у коді: будова справжня, а стиснуті дані — ні.</summary>
internal static class PngExample
{
    /// <summary>Довжина, назва й контрольна сума блока.</summary>
    public const int ChunkOverhead = 12;

    /// <summary>PNG від підпису до IEND; подані блоки лежать між заголовком і даними.</summary>
    public static byte[] BuildPng(int width, int height, params IEnumerable<byte[]> chunks)
    {
        byte[] size = new byte[8];
        BinaryPrimitives.WriteInt32BigEndian(size, width);
        BinaryPrimitives.WriteInt32BigEndian(size.AsSpan(4), height);
        byte[] header = BuildChunk("IHDR", [.. size, 8, 6, 0, 0, 0]);
        byte[] data = BuildChunk("IDAT", "pixels"u8);
        byte[] end = BuildChunk("IEND", []);
        return [.. ImageFormats.PngSignature, .. header, .. chunks.SelectMany(x => x), .. data, .. end];
    }

    public static byte[] BuildChunk(string type, ReadOnlySpan<byte> payload)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, payload.Length);
        byte[] checkedContent = [.. Encoding.ASCII.GetBytes(type), .. payload];
        byte[] checksum = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(checksum, PngChecksum.ComputeChecksum(checkedContent));
        return [.. length, .. checkedContent, .. checksum];
    }
}
