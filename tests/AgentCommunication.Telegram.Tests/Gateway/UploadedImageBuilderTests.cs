using AgentCommunication.Telegram.Gateway;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class UploadedImageBuilderTests
{
    private static readonly InputFile File = new() { name = "image.png" };

    [Fact(DisplayName = "Файлом: документ, який Telegram не має права перетворити на фото")]
    public void BuildImage_WhenFile()
    {
        OutgoingImage image = BuildOutgoing(isFile: true);

        UploadedImage uploaded = UploadedImageBuilder.BuildImage(image, File);

        InputMediaUploadedDocument document = Assert.IsType<InputMediaUploadedDocument>(uploaded.Media);
        DocumentAttribute attribute = Assert.Single(document.attributes);
        DocumentAttributeFilename name = Assert.IsType<DocumentAttributeFilename>(attribute);
        bool isForced = document.flags.HasFlag(InputMediaUploadedDocument.Flags.force_file);
        Assert.True(isForced);
        Assert.Equal(image.MimeType, document.mime_type);
        Assert.Equal(image.FileName, name.file_name);
        Assert.Same(File, document.file);
    }

    [Fact(DisplayName = "Не файлом: звичайне фото")]
    public void BuildImage_WhenPhoto()
    {
        UploadedImage uploaded = UploadedImageBuilder.BuildImage(BuildOutgoing(isFile: false), File);

        InputMediaUploadedPhoto photo = Assert.IsType<InputMediaUploadedPhoto>(uploaded.Media);
        Assert.Same(File, photo.file);
    }

    private static OutgoingImage BuildOutgoing(bool isFile)
    {
        byte[] content = [1, 2, 3];
        return new() { Content = content, FileName = "image.png", MimeType = "image/png", IsFile = isFile };
    }
}
