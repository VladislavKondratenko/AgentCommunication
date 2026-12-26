namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Другі байти міток JPEG, які утиліта розрізняє.</summary>
internal static class JpegMarker
{
    public const byte Prefix = 0xFF;
    public const byte StuffedZero = 0x00;
    public const byte Temporary = 0x01;
    public const byte FirstFrame = 0xC0;
    public const byte HuffmanTables = 0xC4;
    public const byte ReservedFrame = 0xC8;
    public const byte ArithmeticTables = 0xCC;
    public const byte LastFrame = 0xCF;
    public const byte FirstRestart = 0xD0;
    public const byte LastRestart = 0xD7;
    public const byte StartOfImage = 0xD8;
    public const byte EndOfImage = 0xD9;
    public const byte StartOfScan = 0xDA;
    public const byte FirstApplication = 0xE0;
    public const byte Exif = 0xE1;
    public const byte ColorProfile = 0xE2;
    public const byte Adobe = 0xEE;
    public const byte LastApplication = 0xEF;
    public const byte Comment = 0xFE;

    public static bool IsRestart(byte marker)
    {
        return marker is >= FirstRestart and <= LastRestart;
    }

    /// <summary>Чи має сегмент розміри зображення: серед міток кадрів є три, що кадрами не є.</summary>
    public static bool IsFrame(byte marker)
    {
        return marker is >= FirstFrame and <= LastFrame and not (HuffmanTables or ReservedFrame or ArithmeticTables);
    }

    public static bool IsStandalone(byte marker)
    {
        return marker is Temporary or EndOfImage || IsRestart(marker);
    }
}
