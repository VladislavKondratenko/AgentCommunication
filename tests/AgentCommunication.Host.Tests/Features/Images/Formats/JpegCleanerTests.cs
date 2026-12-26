using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Formats;

public sealed class JpegCleanerTests
{
    private const byte Application = 0xE0;

    private readonly byte[] _jfif = ImageExample.BuildSegment(Application, [.. "JFIF\0"u8, 1, 2, 1, 0, 72, 0, 72, 0, 0]);

    [Fact(DisplayName = "JFIF лишається без вбудованої мініатюри, зі щільністю пікселів")]
    public void BuildClean_WhenJfifHasThumbnail()
    {
        byte[] withThumbnail = ImageExample.BuildSegment(
            Application,
            [.. "JFIF\0"u8, 1, 2, 1, 0, 72, 0, 72, 1, 1, 10, 20, 30]);
        byte[] content = ImageExample.BuildJpeg(ImageExample.SmallSide, withThumbnail);
        byte[] expected = ImageExample.BuildJpeg(ImageExample.SmallSide, _jfif);

        byte[] clean = Clean(content);

        Assert.Equal(expected, clean);
    }

    [Fact(DisplayName = "JFXX із мініатюрою, обірваний JFIF й інші дані в APP0 зникають")]
    public void BuildClean_WhenApplicationIsOther()
    {
        byte[] content = ImageExample.BuildJpeg(
            ImageExample.SmallSide,
            _jfif,
            ImageExample.BuildSegment(Application, "JFXX\0\u0010thumbnail"u8),
            ImageExample.BuildSegment(Application, "JFIF\0"u8),
            ImageExample.BuildSegment(Application, "secret"u8));
        byte[] expected = ImageExample.BuildJpeg(ImageExample.SmallSide, _jfif);

        byte[] clean = Clean(content);

        Assert.Equal(expected, clean);
    }

    private static byte[] Clean(byte[] content)
    {
        IReadOnlyList<JpegSegment> segments = JpegSegmentReader.ReadSegments(content);
        ReadOnlyMemory<byte> clean = JpegCleaner.BuildClean(segments);
        return clean.ToArray();
    }
}
