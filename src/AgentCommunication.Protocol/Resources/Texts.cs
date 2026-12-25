using System.Globalization;
using System.Resources;

namespace AgentCommunication.Protocol.Resources;

/// <summary>Тексти для людини мовою CultureInfo.CurrentUICulture (X27).</summary>
internal static class Texts
{
    private const string HostFileMissingFormat = "HostFileMissing";
    private const string HostStartFailedFormat = "HostStartFailed";
    private const string PathNotFullFormat = "PathNotFull";

    public static ResourceManager Resources { get; } = new(typeof(Texts));

    public static string RequestNotRecognized => FindText(nameof(RequestNotRecognized));
    public static string RequestPayloadInvalid => FindText(nameof(RequestPayloadInvalid));
    public static string RequestTooLarge => FindText(nameof(RequestTooLarge));
    public static string MethodUnknown => FindText(nameof(MethodUnknown));
    public static string InternalError => FindText(nameof(InternalError));
    public static string HostUpdating => FindText(nameof(HostUpdating));
    public static string HostNotResponding => FindText(nameof(HostNotResponding));
    public static string ChannelAccessDenied => FindText(nameof(ChannelAccessDenied));
    public static string ChannelUnavailable => FindText(nameof(ChannelUnavailable));
    public static string ResponseTooLarge => FindText(nameof(ResponseTooLarge));
    public static string ResponseNotRecognized => FindText(nameof(ResponseNotRecognized));
    public static string DeliveryUnknown => FindText(nameof(DeliveryUnknown));
    public static string LanguageNotSupported => FindText(nameof(LanguageNotSupported));

    public static string FormatHostFileMissing(string hostPath)
    {
        return FormatText(HostFileMissingFormat, hostPath);
    }

    public static string FormatHostStartFailed(int errorCode)
    {
        return FormatText(HostStartFailedFormat, errorCode);
    }

    public static string FormatPathNotFull(string variable)
    {
        return FormatText(PathNotFullFormat, variable);
    }

    private static string FormatText(string name, object value)
    {
        string format = FindText(name);

        return string.Format(CultureInfo.InvariantCulture, format, value);
    }

    private static string FindText(string name)
    {
        return Resources.GetString(name) ?? throw new MissingManifestResourceException(name);
    }
}
