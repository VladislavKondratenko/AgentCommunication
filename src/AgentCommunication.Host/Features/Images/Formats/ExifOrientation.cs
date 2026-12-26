using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Поворот знімка в EXIF: телефон зберігає кадр як є, а перегляд повертає його за цією позначкою.</summary>
internal static class ExifOrientation
{
    private const ushort OrientationTag = 0x0112;
    private const ushort ShortType = 3;
    private const ushort MinimumRotation = 2;
    private const ushort MaximumRotation = 8;
    private const int TiffHeaderLength = 8;
    private const int DirectoryOffset = 4;
    private const int CountLength = 2;
    private const int EntryLength = 12;
    private const int TypeOffset = 2;
    private const int ValueOffset = 8;
    private const int TemplateValueIndex = 19;

    /// <summary>Стоїть перед EXIF у JPEG; у PNG і WebP його бути не має, але деякі програми пишуть його й туди.</summary>
    public static ReadOnlySpan<byte> Header => "Exif\0\0"u8;

    // Заголовок TIFF і каталог з одного запису — орієнтації.
    private static ReadOnlySpan<byte> Template =>
    [
        0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
        0x00, 0x01,
        0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00,
    ];

    /// <summary>Null — повороту немає або EXIF не читається: на саме зображення це не впливає.</summary>
    public static byte? FindRotation(ReadOnlySpan<byte> exif)
    {
        ReadOnlySpan<byte> tiff = exif.StartsWith(Header) ? exif[Header.Length..] : exif;
        bool isLittleEndian = tiff.StartsWith("II*\0"u8);
        bool isTiff = isLittleEndian || tiff.StartsWith("MM\0*"u8);
        if (isTiff is false || tiff.Length < TiffHeaderLength)
        {
            return null;
        }

        uint offset = ReadUInt32(tiff[DirectoryOffset..], isLittleEndian);
        if (offset > tiff.Length - CountLength)
        {
            return null;
        }

        return FindRotation(tiff[(int)offset..], isLittleEndian);
    }

    private static byte? FindRotation(ReadOnlySpan<byte> directory, bool isLittleEndian)
    {
        int count = ReadUInt16(directory, isLittleEndian);
        ReadOnlySpan<byte> entries = directory[CountLength..];
        for (int index = 0; index < count && entries.Length >= EntryLength; index++)
        {
            if (ReadUInt16(entries, isLittleEndian) == OrientationTag)
            {
                return ReadRotation(entries, isLittleEndian);
            }

            entries = entries[EntryLength..];
        }

        return null;
    }

    public static byte[] BuildExif(byte rotation)
    {
        byte[] exif = Template.ToArray();
        exif[TemplateValueIndex] = rotation;
        return exif;
    }

    private static byte? ReadRotation(ReadOnlySpan<byte> entry, bool isLittleEndian)
    {
        ushort type = ReadUInt16(entry[TypeOffset..], isLittleEndian);
        ushort value = ReadUInt16(entry[ValueOffset..], isLittleEndian);
        return type == ShortType && value is >= MinimumRotation and <= MaximumRotation ? (byte)value : null;
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> source, bool isLittleEndian)
    {
        return isLittleEndian
            ? BinaryPrimitives.ReadUInt16LittleEndian(source)
            : BinaryPrimitives.ReadUInt16BigEndian(source);
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> source, bool isLittleEndian)
    {
        return isLittleEndian
            ? BinaryPrimitives.ReadUInt32LittleEndian(source)
            : BinaryPrimitives.ReadUInt32BigEndian(source);
    }
}
