using System.Buffers.Binary;
using System.Text;

namespace AgentCommunication.Host.Tests.Features.Images.Mocks;

/// <summary>Найменші файли зображень, складені в коді: будова справжня, а пікселів немає.</summary>
internal static class ImageExample
{
    public const int SmallSide = 100;
    public const string Location = "GPS 50.4501 30.5234";

    /// <summary>Закінчується екранованим FF 00 і міткою перезапуску: обидва — частина даних, а не кінець.</summary>
    public static readonly byte[] ScanData = [0x11, 0xFF, 0x00, 0x22, 0xFF, 0xD0, 0x33];

    public static byte[] BuildPng(int width, int height)
    {
        byte[] size = new byte[8];
        BinaryPrimitives.WriteInt32BigEndian(size, width);
        BinaryPrimitives.WriteInt32BigEndian(size.AsSpan(4), height);
        return [0x89, .. "PNG\r\n"u8, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, .. "IHDR"u8, .. size];
    }

    public static byte[] BuildWebp()
    {
        return [.. "RIFF"u8, 0x04, 0x00, 0x00, 0x00, .. "WEBP"u8];
    }

    public static byte[] BuildSegment(byte marker, ReadOnlySpan<byte> payload)
    {
        const int sizeLength = 2;
        byte[] length = new byte[sizeLength];
        int segmentLength = payload.Length + sizeLength;
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)segmentLength);
        return [0xFF, marker, .. length, .. payload];
    }

    /// <summary>JPEG від мітки початку до мітки кінця; між ними — подані сегменти, кадр і стиснуті дані.</summary>
    public static byte[] BuildJpeg(int width, params IEnumerable<byte[]> segments)
    {
        byte[] size = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(size, SmallSide);
        BinaryPrimitives.WriteUInt16BigEndian(size.AsSpan(2), (ushort)width);
        byte[] frame = BuildSegment(0xC0, [8, .. size, 1, 1, 0x11, 0]);
        byte[] scan = BuildSegment(0xDA, [1, 1, 0, 0, 63, 0]);
        return [0xFF, 0xD8, .. segments.SelectMany(x => x), .. frame, .. scan, .. ScanData, 0xFF, 0xD9];
    }

    /// <summary>APP1 із EXIF у порядку байтів Intel: поворот і текст геолокації.</summary>
    public static byte[] BuildExif(byte orientation)
    {
        byte[] location = Encoding.ASCII.GetBytes(Location);
        return BuildSegment(
            0xE1,
            [
                .. "Exif\0\0II*\0"u8, 8, 0, 0, 0,
                2, 0,
                0x0F, 0x01, 2, 0, 1, 0, 0, 0, 0, 0, 0, 0,
                0x12, 0x01, 3, 0, 1, 0, 0, 0, orientation, 0, 0, 0,
                0, 0, 0, 0,
                .. location,
            ]);
    }
}
