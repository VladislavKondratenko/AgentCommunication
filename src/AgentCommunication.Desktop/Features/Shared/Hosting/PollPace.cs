namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Як часто опитувати фоновий процес.</summary>
internal enum PollPace
{
    None = 0,
    Window = 1,
    Tray = 2,
}
