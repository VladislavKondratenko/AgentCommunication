using System.Globalization;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Відмови щодо самого зображення, однакові в обидва боки, і щодо файла з групи.</summary>
internal static class AttachmentErrors
{
    private const long BytesPerMegabyte = 1024 * 1024;

    public static GatewayException BuildMissing(AttachmentKind kind)
    {
        NoticeCode code = kind == AttachmentKind.File ? NoticeCode.FileMissing : NoticeCode.ImageMissing;
        return new(GatewayFailure.InvalidRequest, code);
    }

    public static GatewayException BuildTooLarge(AttachmentKind kind)
    {
        const long megabytes = AttachmentLimits.MaximumBytes / BytesPerMegabyte;
        NoticeCode code = kind == AttachmentKind.File ? NoticeCode.FileTooLarge : NoticeCode.ImageTooLarge;
        return new(GatewayFailure.InvalidRequest, code)
        {
            Detail = megabytes.ToString(CultureInfo.InvariantCulture),
        };
    }
}
