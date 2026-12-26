using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Ділить JPEG на сегменти до мітки кінця; за нею телефони дописують інші знімки й відео зі своєю геолокацією.</summary>
internal static class JpegSegmentReader
{
    private const int MarkerLength = 2;
    private const int SizeLength = 2;

    /// <summary>Файл, що не доходить до мітки кінця або порушує будову, — DomainException з InvalidInput.</summary>
    public static IReadOnlyList<JpegSegment> ReadSegments(ReadOnlyMemory<byte> image)
    {
        if (image.Length < MarkerLength)
        {
            throw DamagedImage.BuildException();
        }

        JpegSegment segment = new() { Marker = JpegMarker.StartOfImage, Content = image[..MarkerLength] };
        List<JpegSegment> segments = [segment];
        ReadOnlyMemory<byte> rest = image[MarkerLength..];
        while (segment.Marker is not JpegMarker.EndOfImage)
        {
            segment = ReadSegment(rest);
            segments.Add(segment);
            rest = rest[segment.Content.Length..];
        }

        return segments;
    }

    private static JpegSegment ReadSegment(ReadOnlyMemory<byte> rest)
    {
        // Перед міткою стандарт дозволяє скільки завгодно байтів заповнення.
        int markerIndex = rest.Span.IndexOfAnyExcept(JpegMarker.Prefix);
        if (markerIndex <= 0)
        {
            throw DamagedImage.BuildException();
        }

        byte marker = rest.Span[markerIndex];
        int sizeIndex = markerIndex + 1;
        if (JpegMarker.IsStandalone(marker))
        {
            return new() { Marker = marker, Content = rest[..sizeIndex] };
        }

        return marker is JpegMarker.StuffedZero or JpegMarker.StartOfImage
            ? throw DamagedImage.BuildException()
            : ReadSizedSegment(rest, sizeIndex);
    }

    private static JpegSegment ReadSizedSegment(ReadOnlyMemory<byte> rest, int sizeIndex)
    {
        int payloadIndex = sizeIndex + SizeLength;
        if (rest.Length < payloadIndex)
        {
            throw DamagedImage.BuildException();
        }

        int end = sizeIndex + BinaryPrimitives.ReadUInt16BigEndian(rest.Span[sizeIndex..]);
        if (end < payloadIndex || end > rest.Length)
        {
            throw DamagedImage.BuildException();
        }

        byte marker = rest.Span[sizeIndex - 1];
        int scanLength = marker is JpegMarker.StartOfScan ? FindScanLength(rest.Span[end..]) : 0;
        int contentLength = end + scanLength;
        return new() { Marker = marker, Content = rest[..contentLength], Payload = rest[payloadIndex..end] };
    }

    // Довжини стиснутих даних у файлі немає: вони тривають до першої мітки, що не є їхньою частиною.
    private static int FindScanLength(ReadOnlySpan<byte> scan)
    {
        int position = 0;
        while (position < scan.Length)
        {
            int prefixIndex = scan[position..].IndexOf(JpegMarker.Prefix);
            int markerIndex = position + prefixIndex + 1;
            if (prefixIndex < 0 || markerIndex == scan.Length)
            {
                break;
            }

            byte marker = scan[markerIndex];
            if (marker is not JpegMarker.StuffedZero && JpegMarker.IsRestart(marker) is false)
            {
                return markerIndex - 1;
            }

            position = markerIndex + 1;
        }

        throw DamagedImage.BuildException();
    }
}
