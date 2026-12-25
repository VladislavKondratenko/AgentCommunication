namespace AgentCommunication.Desktop.Features.Shared.Frames;

/// <summary>Чим вікно відрізняється в різних системах.</summary>
internal interface IWindowPlatform
{
    /// <summary>true — кнопки вікна малює система поверх нашого вмісту (macOS); false — малюємо їх самі.</summary>
    public bool HasNativeButtons { get; }
}
