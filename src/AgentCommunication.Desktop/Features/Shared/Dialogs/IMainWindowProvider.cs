using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Головне вікно: власник системних діалогів.</summary>
internal interface IMainWindowProvider
{
    public Window GetMainWindow();
}
