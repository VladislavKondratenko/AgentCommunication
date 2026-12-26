using System.Globalization;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Відмови щодо самого зображення, однакові в обидва боки.</summary>
internal static class ImageErrors
{
    private const long BytesPerMegabyte = 1024 * 1024;

    public static GatewayException BuildMissing() => new(GatewayFailure.InvalidRequest, NoticeCode.ImageMissing);

    public static GatewayException BuildTooLarge()
    {
        const long megabytes = ImageLimits.MaximumBytes / BytesPerMegabyte;
        return new(GatewayFailure.InvalidRequest, NoticeCode.ImageTooLarge)
        {
            Detail = megabytes.ToString(CultureInfo.InvariantCulture),
        };
    }
}
