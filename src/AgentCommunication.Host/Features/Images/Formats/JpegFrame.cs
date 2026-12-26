using System.Buffers.Binary;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Кадр JPEG: сегмент, у якому записано розміри.</summary>
internal static class JpegFrame
{
    private const int HeightOffset = 1;
    private const int WidthOffset = 3;
    private const int SizeEnd = 5;

    /// <summary>Немає кадру чи стиснутих даних — DomainException з InvalidInput.</summary>
    public static ImageSize ReadSize(IReadOnlyList<JpegSegment> segments)
    {
        JpegSegment? frame = segments.FirstOrDefault(x => JpegMarker.IsFrame(x.Marker));
        bool hasScan = segments.Any(x => x.Marker is JpegMarker.StartOfScan);
        if (frame is null || frame.Payload.Length < SizeEnd || hasScan is false)
        {
            throw DamagedImage.BuildException();
        }

        int height = BinaryPrimitives.ReadUInt16BigEndian(frame.Payload.Span[HeightOffset..]);
        int width = BinaryPrimitives.ReadUInt16BigEndian(frame.Payload.Span[WidthOffset..]);
        return ImageSize.BuildFromSides(width, height);
    }
}
