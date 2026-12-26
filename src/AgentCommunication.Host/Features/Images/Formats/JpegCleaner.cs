using System.Buffers;
using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Прибирає з JPEG метадані: у них буває геолокація, модель телефона й мініатюра необрізаного знімка (X53).</summary>
internal static class JpegCleaner
{
    private const int SizeLength = 2;
    private const int JfifThumbnailOffset = 12;
    private const int JfifLength = 14;

    /// <summary>Складає файл без метаданих; від EXIF лишається тільки поворот, без якого знімок ліг би набік.</summary>
    public static ReadOnlyMemory<byte> BuildClean(IReadOnlyList<JpegSegment> segments)
    {
        JpegSegment? rotated = segments.FirstOrDefault(x => FindRotation(x) is not null);
        ArrayBufferWriter<byte> writer = new();
        foreach (JpegSegment segment in segments)
        {
            if (IsNeeded(segment))
            {
                writer.Write(segment.Content.Span);
            }
            else if (IsJfif(segment))
            {
                WriteJfif(writer, segment);
            }
            else if (ReferenceEquals(segment, rotated) && FindRotation(segment) is byte rotation)
            {
                byte[] exif = [.. ExifOrientation.Header, .. ExifOrientation.BuildExif(rotation)];
                WriteSegment(writer, segment.Marker, exif);
            }
        }

        return writer.WrittenMemory;
    }

    private static byte? FindRotation(JpegSegment segment)
    {
        return segment.Marker is JpegMarker.Exif ? ExifOrientation.FindRotation(segment.Payload.Span) : null;
    }

    // Перелік дозволеного, а не забороненого: камери пишуть власні дані, зокрема GPS, і в інші службові сегменти.
    private static bool IsNeeded(JpegSegment segment)
    {
        return segment.Marker switch
        {
            JpegMarker.Adobe => true,
            // У тій самій мітці лежить і покажчик на додаткові знімки за кінцем файла, яких уже немає.
            JpegMarker.ColorProfile => segment.Payload.Span.StartsWith("ICC_PROFILE\0"u8),
            JpegMarker.Comment => false,
            >= JpegMarker.FirstApplication and <= JpegMarker.LastApplication => false,
            _ => true,
        };
    }

    private static bool IsJfif(JpegSegment segment)
    {
        return segment.Marker is JpegMarker.FirstApplication
            && segment.Payload.Length >= JfifLength
            && segment.Payload.Span.StartsWith("JFIF\0"u8);
    }

    // Мініатюра могла лишитися від зображення до обрізання, тож її сторони стають нульовими, а дані зникають.
    private static void WriteJfif(ArrayBufferWriter<byte> writer, JpegSegment segment)
    {
        byte[] payload = [.. segment.Payload.Span[..JfifThumbnailOffset], 0, 0];
        WriteSegment(writer, segment.Marker, payload);
    }

    private static void WriteSegment(ArrayBufferWriter<byte> writer, byte marker, ReadOnlySpan<byte> payload)
    {
        ushort size = (ushort)(payload.Length + SizeLength);
        writer.Write([JpegMarker.Prefix, marker]);
        BinaryPrimitives.WriteUInt16BigEndian(writer.GetSpan(SizeLength), size);
        writer.Advance(SizeLength);
        writer.Write(payload);
    }
}
