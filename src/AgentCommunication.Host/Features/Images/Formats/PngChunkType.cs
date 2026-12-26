namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Назви блоків PNG, які утиліта розрізняє.</summary>
internal static class PngChunkType
{
    public const string Header = "IHDR";
    public const string Data = "IDAT";
    public const string End = "IEND";
    public const string Exif = "eXIf";

    /// <summary>Чи потрібен блок, щоб показати зображення: палітра, прозорість, кольори, щільність пікселів, анімація.</summary>
    public static bool IsNeeded(string type)
    {
        return type is Header or "PLTE" or "tRNS" or Data or End
            or "gAMA" or "cHRM" or "sRGB" or "iCCP" or "cICP" or "sBIT" or "bKGD" or "pHYs"
            or "acTL" or "fcTL" or "fdAT";
    }
}
