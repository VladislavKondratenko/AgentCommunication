using System.Text;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Formats;

public sealed class ImageFormatsTests
{
    [Fact(DisplayName = "PNG, JPEG і WebP розпізнаються за вмістом")]
    public void GetFormat_WhenContentIsImage()
    {
        byte[] png = ImageExample.BuildPng(ImageExample.SmallSide, ImageExample.SmallSide);
        byte[] jpeg = ImageExample.BuildJpeg(ImageExample.SmallSide);
        byte[] webp = ImageExample.BuildWebp();

        ImageFormat[] formats =
        [
            ImageFormats.GetFormat(png),
            ImageFormats.GetFormat(jpeg),
            ImageFormats.GetFormat(webp),
        ];

        Assert.Equal(ImageFormats.All, formats);
    }

    [Theory(DisplayName = "Інший чи обірваний вміст — відмова")]
    [InlineData("")]
    [InlineData("RIFF")]
    [InlineData("RIFF1234WAVE")]
    [InlineData("GIF89a")]
    [InlineData("<svg/>")]
    public void GetFormat_WhenContentIsOther(string text)
    {
        byte[] content = Encoding.ASCII.GetBytes(text);

        DomainException exception = Assert.Throws<DomainException>(() => ImageFormats.GetFormat(content));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Images_NotImage, exception.Message);
    }
}
