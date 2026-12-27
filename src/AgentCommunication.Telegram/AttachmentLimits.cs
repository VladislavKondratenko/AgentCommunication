namespace AgentCommunication.Telegram;

/// <summary>Межі вкладень: зображень в обидва боки (X52, X53) і файлів із групи (X59).</summary>
public static class AttachmentLimits
{
    public const long MaximumBytes = 20 * 1024 * 1024;
    /// <summary>Довша сторона, до якої Telegram не псує дрібного тексту стисненням; більше — лише файлом.</summary>
    public const int MaximumPhotoSide = 1280;
    /// <summary>Довжина підпису разом із позначкою агента.</summary>
    public const int MaximumCaptionLength = 1024;
}
