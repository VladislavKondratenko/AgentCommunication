using TL;

namespace AgentCommunication.Telegram.Gateway;

internal static class UploadedImageBuilder
{
    public static UploadedImage BuildImage(OutgoingImage image, InputFileBase file)
    {
        return new() { Media = image.IsFile ? BuildDocument(image, file) : new InputMediaUploadedPhoto { file = file } };
    }

    private static InputMediaUploadedDocument BuildDocument(OutgoingImage image, InputFileBase file)
    {
        DocumentAttributeFilename name = new() { file_name = image.FileName };
        return new()
        {
            file = file,
            mime_type = image.MimeType,
            attributes = [name],
            // Без цієї ознаки Telegram сам перетворив би зображення на стиснене фото.
            flags = InputMediaUploadedDocument.Flags.force_file,
        };
    }
}
