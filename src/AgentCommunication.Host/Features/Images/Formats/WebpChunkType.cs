namespace AgentCommunication.Host.Features.Images.Formats;

/// <summary>Назви блоків WebP, які утиліта розрізняє.</summary>
internal static class WebpChunkType
{
    public const string Extended = "VP8X";
    public const string Lossy = "VP8 ";
    public const string Lossless = "VP8L";
    public const string Alpha = "ALPH";
    public const string ColorProfile = "ICCP";
    public const string Animation = "ANIM";
    public const string Frame = "ANMF";
    public const string Exif = "EXIF";

    /// <summary>Чи лежать у блоці самі пікселі.</summary>
    public static bool IsBitmap(string type)
    {
        return type is Lossy or Lossless;
    }
}
