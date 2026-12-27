using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Send;

internal sealed class ImageFileReader : IImageFileReader
{
    private const long BytesInMegabyte = 1024 * 1024;

    public async ValueTask<ReadOnlyMemory<byte>> ReadAsync(string path, CancellationToken cancellationToken)
    {
        // Поточна тека фонового процесу — не тека агента, тож відносний шлях указав би на інший файл.
        if (Path.IsPathFullyQualified(path) is false)
        {
            throw BuildException(Texts.Images_PathNotFull, path);
        }

        try
        {
            return await ReadCoreAsync(path, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw BuildException(Texts.Images_FileUnreadable, path);
        }
    }

    private static async ValueTask<ReadOnlyMemory<byte>> ReadCoreAsync(string path, CancellationToken cancellationToken)
    {
        FileInfo file = new(path);
        if (file.Exists is false)
        {
            throw BuildException(Texts.Images_FileNotFound, path);
        }

        long length = file.ResolveLinkTarget(returnFinalTarget: true) is FileInfo target ? target.Length : file.Length;
        if (length > AttachmentLimits.MaximumBytes)
        {
            throw BuildException(Texts.Images_FileTooLarge, AttachmentLimits.MaximumBytes / BytesInMegabyte);
        }

        // Порожніми виглядають і канали та пристрої Unix: їх відкриття чекало б без кінця.
        if (length == 0)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.Images_NotImage);
        }

        byte[] content = new byte[length];
        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        int count = await stream.ReadAtLeastAsync(content, content.Length, throwOnEndOfStream: false, cancellationToken);
        return content.AsMemory(0, count);
    }

    private static DomainException BuildException(string template, object value)
    {
        string message = Texts.Format(template, value);
        return new(ErrorCode.InvalidInput, message);
    }
}
