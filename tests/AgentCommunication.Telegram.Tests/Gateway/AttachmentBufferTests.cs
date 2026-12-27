using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class AttachmentBufferTests
{
    private readonly byte[] _wholeLimit = new byte[AttachmentLimits.MaximumBytes];
    private readonly byte[] _extra = [1];

    [Fact(DisplayName = "Справжніх байтів більше за межу: запис обривається, хоч би який розмір було заявлено")]
    public async Task WriteAsync_WhenContentIsLargerThanLimit()
    {
        using AttachmentBuffer buffer = new(AttachmentKind.Image);
        await buffer.WriteAsync(_wholeLimit.AsMemory());

        GatewayException fromArray = await Assert.ThrowsAsync<GatewayException>(
            () => buffer.WriteAsync(_extra, 0, _extra.Length));
        GatewayException fromMemory = await Assert.ThrowsAsync<GatewayException>(
            () => buffer.WriteAsync(_extra.AsMemory()).AsTask());
        GatewayException fromSpan = Assert.Throws<GatewayException>(() => buffer.Write(_extra.AsSpan()));

        Assert.Equal(NoticeCode.ImageTooLarge, fromArray.Notice.Code);
        Assert.Equal(NoticeCode.ImageTooLarge, fromMemory.Notice.Code);
        Assert.Equal(NoticeCode.ImageTooLarge, fromSpan.Notice.Code);
        Assert.Equal(AttachmentLimits.MaximumBytes, buffer.Length);
    }

    [Fact(DisplayName = "Про завеликий файл сказано як про файл, а не зображення")]
    public void Write_WhenFileIsTooLarge()
    {
        using AttachmentBuffer buffer = new(AttachmentKind.File);
        buffer.Write(_wholeLimit, 0, _wholeLimit.Length);

        GatewayException exception = Assert.Throws<GatewayException>(() => buffer.Write(_extra, 0, _extra.Length));

        Assert.Equal(NoticeCode.FileTooLarge, exception.Notice.Code);
    }

    [Fact(DisplayName = "Частина далеко за межею обривається, навіть коли попередні ще не прийшли")]
    public void Write_WhenPartStartsAfterLimit()
    {
        using AttachmentBuffer buffer = new(AttachmentKind.Image);
        buffer.Position = AttachmentLimits.MaximumBytes;

        GatewayException exception = Assert.Throws<GatewayException>(() => buffer.Write(_extra, 0, _extra.Length));

        Assert.Equal(NoticeCode.ImageTooLarge, exception.Notice.Code);
    }
}
