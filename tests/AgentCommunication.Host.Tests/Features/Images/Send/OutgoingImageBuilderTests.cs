using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Images.Send;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Send;

public sealed class OutgoingImageBuilderTests
{
    private const byte Exif = 0xE1;
    private const byte ColorProfile = 0xE2;
    private const byte Photoshop = 0xED;
    private const byte Adobe = 0xEE;
    private const byte Comment = 0xFE;
    private const byte NoRotation = 1;
    private const byte Rotation = 6;

    private readonly OutgoingImageBuilder _builder = new();

    [Theory(DisplayName = "Довша сторона понад 1280 або вдвадцятеро довша за коротшу — файлом, інакше фото; назва стала")]
    [InlineData(1280, 64, false)]
    [InlineData(64, 1280, false)]
    [InlineData(1280, 63, true)]
    [InlineData(1280, 10, true)]
    [InlineData(1281, 1000, true)]
    [InlineData(1000, 1281, true)]
    public void BuildImage_WhenPng(int width, int height, bool isFile)
    {
        byte[] content = PngExample.BuildPng(width, height);

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal("image.png", image.FileName);
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal(isFile, image.IsFile);
        Assert.Equal(content, image.Content.ToArray());
    }

    [Theory(DisplayName = "Невелике за розмірами, але важче за 10 МБ — файлом; вага — після чищення")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void BuildImage_WhenPngIsHeavy(int excess, bool isFile)
    {
        const int maximumPhotoBytes = 10 * 1024 * 1024;
        byte[] text = PngExample.BuildChunk("tEXt", "source"u8);
        byte[] light = PngExample.BuildPng(ImageExample.SmallSide, ImageExample.SmallSide);
        int fillerLength = maximumPhotoBytes - light.Length - PngExample.ChunkOverhead + excess;
        byte[] filler = PngExample.BuildChunk("IDAT", new byte[fillerLength]);
        byte[] content = PngExample.BuildPng(ImageExample.SmallSide, ImageExample.SmallSide, text, filler);

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal(maximumPhotoBytes + excess, image.Content.Length);
        Assert.Equal(isFile, image.IsFile);
    }

    [Theory(DisplayName = "JPEG: розмір із кадру вирішує, фото це чи файл")]
    [InlineData(1280, false)]
    [InlineData(1281, true)]
    public void BuildImage_WhenJpeg(int width, bool isFile)
    {
        byte[] content = ImageExample.BuildJpeg(width);

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal("image.jpg", image.FileName);
        Assert.Equal(isFile, image.IsFile);
        Assert.Equal(content, image.Content.ToArray());
    }

    [Fact(DisplayName = "WebP завжди йде файлом")]
    public void BuildImage_WhenWebp()
    {
        byte[] content = WebpExample.BuildFile(WebpExample.BuildChunk("VP8L", WebpExample.Bitmap));

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal("image.webp", image.FileName);
        Assert.True(image.IsFile);
        Assert.Equal(content, image.Content.ToArray());
    }

    [Fact(DisplayName = "Метадані JPEG зникають, а профіль кольору, мітка Adobe й саме зображення лишаються")]
    public void BuildImage_WhenJpegHasMetadata()
    {
        byte[] profile = ImageExample.BuildSegment(ColorProfile, "ICC_PROFILE\0profile"u8);
        byte[] adobe = ImageExample.BuildSegment(Adobe, "Adobe"u8);
        byte[] expected = ImageExample.BuildJpeg(ImageExample.SmallSide, profile, adobe);
        byte[] content = ImageExample.BuildJpeg(
            ImageExample.SmallSide,
            ImageExample.BuildExif(NoRotation),
            ImageExample.BuildSegment(Exif, "http://ns.adobe.com/xap/1.0/\0<gps/>"u8),
            profile,
            ImageExample.BuildSegment(ColorProfile, "MPF\0second image"u8),
            ImageExample.BuildSegment(Photoshop, "Photoshop"u8),
            adobe,
            ImageExample.BuildSegment(Comment, "comment"u8));

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal(expected, image.Content.ToArray());
    }

    [Fact(DisplayName = "Дописане за кінцем JPEG — інший знімок чи відео зі своєю геолокацією — не надсилається")]
    public void BuildImage_WhenJpegHasTrailer()
    {
        byte[] expected = ImageExample.BuildJpeg(ImageExample.SmallSide);
        byte[] trailer = ImageExample.BuildJpeg(ImageExample.SmallSide, ImageExample.BuildExif(NoRotation));
        byte[] content = [.. expected, .. trailer];

        OutgoingImage image = _builder.BuildImage(content);

        Assert.Equal(expected, image.Content.ToArray());
    }

    [Fact(DisplayName = "Поворот знімка зберігається, а геолокація поруч із ним — ні")]
    public void BuildImage_WhenJpegIsRotated()
    {
        byte[] minimalExif = ImageExample.BuildSegment(
            Exif,
            [
                .. "Exif\0\0MM\0*"u8, 0, 0, 0, 8,
                0, 1,
                0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, Rotation, 0, 0,
                0, 0, 0, 0,
            ]);
        byte[] expected = ImageExample.BuildJpeg(ImageExample.SmallSide, minimalExif);
        byte[] content = ImageExample.BuildJpeg(ImageExample.SmallSide, ImageExample.BuildExif(Rotation));

        OutgoingImage image = _builder.BuildImage(content);
        OutgoingImage repeated = _builder.BuildImage(image.Content);

        Assert.Equal(expected, image.Content.ToArray());
        Assert.Equal(expected, repeated.Content.ToArray());
    }

    [Fact(DisplayName = "JPEG, обірваний будь-де, — відмова, а не пошкоджене зображення в групі")]
    public void BuildImage_WhenJpegIsCut()
    {
        const int signatureLength = 3;
        byte[] content = ImageExample.BuildJpeg(ImageExample.SmallSide, ImageExample.BuildExif(Rotation));

        for (int length = signatureLength; length < content.Length; length++)
        {
            byte[] cut = content[..length];
            DomainException exception = Assert.Throws<DomainException>(() => _builder.BuildImage(cut));
            Assert.Equal(Texts.Images_Damaged, exception.Message);
        }
    }

    [Fact(DisplayName = "PNG з нульовою стороною — відмова")]
    public void BuildImage_WhenPngIsDamaged()
    {
        byte[] empty = PngExample.BuildPng(0, ImageExample.SmallSide);

        DomainException exception = Assert.Throws<DomainException>(() => _builder.BuildImage(empty));

        Assert.Equal(Texts.Images_Damaged, exception.Message);
    }
}
