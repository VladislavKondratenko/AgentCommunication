namespace AgentCommunication.Desktop.Features.Tray;

/// <summary>Значок у треї (macOS — у рядку меню).</summary>
internal interface ITrayIcon
{
    public event EventHandler? OpenRequested;
    public event EventHandler? ExitRequested;
    /// <summary>false — система не має трею: сховане вікно вже не було б як повернути.</summary>
    public bool IsAvailable { get; }
    public void Start();
}
