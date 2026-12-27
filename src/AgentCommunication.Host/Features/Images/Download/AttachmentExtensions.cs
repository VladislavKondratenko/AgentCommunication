using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Images.Formats;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Розширення тимчасових файлів; їх обирає лише утиліта.</summary>
internal static class AttachmentExtensions
{
    /// <summary>Однакове для всіх файлів: за ним нічого не запуститься й не відкриється саме (X59).</summary>
    public const string File = "file";

    private static readonly IReadOnlyList<string> Files = [File];
    private static readonly IReadOnlyList<string> Images = [.. ImageFormats.All.Select(ImageFormats.GetExtension)];

    public static IReadOnlyList<string> GetPossible(AttachmentKind kind)
    {
        return kind == AttachmentKind.File ? Files : Images;
    }

    /// <summary>Замість зображення прийшло щось інше — DomainException з InvalidInput; вміст файла не перевіряється.</summary>
    public static string GetExtension(AttachmentKind kind, ReadOnlySpan<byte> content)
    {
        if (kind == AttachmentKind.File)
        {
            return File;
        }

        ImageFormat format = ImageFormats.GetFormat(content);
        return ImageFormats.GetExtension(format);
    }
}
