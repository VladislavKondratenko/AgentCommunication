using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class ImageBufferTests
{
    private readonly byte[] _wholeLimit = new byte[ImageLimits.MaximumBytes];
    private readonly byte[] _extra = [1];

    [Fact(DisplayName = "Справжніх байтів більше за межу: запис обривається, хоч би який розмір було заявлено")]
    public async Task WriteAsync_WhenContentIsLargerThanLimit()
    {
        using ImageBuffer buffer = new();
        await buffer.WriteAsync(_wholeLimit.AsMemory());

        GatewayException fromArray = await Assert.ThrowsAsync<GatewayException>(
            () => buffer.WriteAsync(_extra, 0, _extra.Length));
        GatewayException fromMemory = await Assert.ThrowsAsync<GatewayException>(
            () => buffer.WriteAsync(_extra.AsMemory()).AsTask());
        GatewayException fromSpan = Assert.Throws<GatewayException>(() => buffer.Write(_extra.AsSpan()));

        Assert.Equal(NoticeCode.ImageTooLarge, fromArray.Notice.Code);
        Assert.Equal(NoticeCode.ImageTooLarge, fromMemory.Notice.Code);
        Assert.Equal(NoticeCode.ImageTooLarge, fromSpan.Notice.Code);
        Assert.Equal(ImageLimits.MaximumBytes, buffer.Length);
    }

    [Fact(DisplayName = "Частина далеко за межею обривається, навіть коли попередні ще не прийшли")]
    public void Write_WhenPartStartsAfterLimit()
    {
        using ImageBuffer buffer = new();
        buffer.Position = ImageLimits.MaximumBytes;

        GatewayException exception = Assert.Throws<GatewayException>(() => buffer.Write(_extra, 0, _extra.Length));

        Assert.Equal(NoticeCode.ImageTooLarge, exception.Notice.Code);
    }
}
