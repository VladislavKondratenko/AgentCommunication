using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shell;

/// <summary>Ховає головне вікно в трей замість закриття й показує його знову.</summary>
internal interface IMainWindowPresenter
{
    public void Track(Window window);
    public void Open();
}
