using System.Diagnostics;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Формат визначає лише вміст: назві файла й типу, які назвав хтось інший, вірити не можна (A5).</summary>
internal static class ImageFormats
{
    public const string PngExtension = "png";
    public const string JpegExtension = "jpg";
    public const string WebpExtension = "webp";

    private const int WebpMarkOffset = 8;

    public static readonly IReadOnlyList<ImageFormat> All = [ImageFormat.Png, ImageFormat.Jpeg, ImageFormat.Webp];

    public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    /// <summary>Вміст іншого формату — DomainException з InvalidInput.</summary>
    public static ImageFormat GetFormat(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(PngSignature))
        {
            return ImageFormat.Png;
        }

        if (content.StartsWith(JpegSignature))
        {
            return ImageFormat.Jpeg;
        }

        // Між двома мітками WebP лежить довжина файла.
        bool isWebp = content.StartsWith("RIFF"u8)
            && content.Length > WebpMarkOffset
            && content[WebpMarkOffset..].StartsWith("WEBP"u8);
        return isWebp ? ImageFormat.Webp : throw new DomainException(ErrorCode.InvalidInput, Texts.Images_NotImage);
    }

    public static string GetExtension(ImageFormat format)
    {
        return format switch
        {
            ImageFormat.Png => PngExtension,
            ImageFormat.Jpeg => JpegExtension,
            ImageFormat.Webp => WebpExtension,
            _ => throw new UnreachableException(),
        };
    }

    public static string GetMimeType(ImageFormat format)
    {
        return format switch
        {
            ImageFormat.Png => "image/png",
            ImageFormat.Jpeg => "image/jpeg",
            ImageFormat.Webp => "image/webp",
            _ => throw new UnreachableException(),
        };
    }
}
