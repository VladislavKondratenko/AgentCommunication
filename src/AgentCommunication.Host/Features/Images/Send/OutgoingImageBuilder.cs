using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Send;

internal sealed class OutgoingImageBuilder : IOutgoingImageBuilder
{
    private const string BaseName = "image";
    // Межі Telegram: фото, що їх порушує, сервер відхиляє.
    private const int MaximumPhotoRatio = 20;
    private const int MaximumPhotoBytes = 10 * 1024 * 1024;

    public OutgoingImage BuildImage(ReadOnlyMemory<byte> content)
    {
        ImageFormat format = ImageFormats.GetFormat(content.Span);
        string extension = ImageFormats.GetExtension(format);
        OutgoingImage image = new()
        {
            Content = content,
            FileName = $"{BaseName}.{extension}",
            MimeType = ImageFormats.GetMimeType(format),
            // WebP, надісланий як фото, Telegram перетворює на стікер.
            IsFile = true,
        };

        return format switch
        {
            ImageFormat.Png => CleanPng(image),
            ImageFormat.Jpeg => CleanJpeg(image),
            _ => CleanWebp(image),
        };
    }

    private static OutgoingImage CleanPng(OutgoingImage image)
    {
        IReadOnlyList<PngChunk> chunks = PngChunkReader.ReadChunks(image.Content);
        ImageSize size = PngHeader.ReadSize(chunks);
        ReadOnlyMemory<byte> clean = PngCleaner.BuildClean(chunks);
        return image with { Content = clean, IsFile = IsFile(size, clean.Length) };
    }

    private static OutgoingImage CleanJpeg(OutgoingImage image)
    {
        IReadOnlyList<JpegSegment> segments = JpegSegmentReader.ReadSegments(image.Content);
        ImageSize size = JpegFrame.ReadSize(segments);
        ReadOnlyMemory<byte> clean = JpegCleaner.BuildClean(segments);
        return image with { Content = clean, IsFile = IsFile(size, clean.Length) };
    }

    private static OutgoingImage CleanWebp(OutgoingImage image)
    {
        IReadOnlyList<WebpChunk> chunks = WebpChunkReader.ReadFile(image.Content);
        return image with { Content = WebpCleaner.BuildClean(chunks) };
    }

    private static bool IsFile(ImageSize size, int contentLength)
    {
        return size.LongerSide > AttachmentLimits.MaximumPhotoSide
            || size.LongerSide > size.ShorterSide * MaximumPhotoRatio
            || contentLength > MaximumPhotoBytes;
    }
}
