namespace AgentCommunication.Desktop.Features.Shared.Frames;

internal sealed class WindowPlatform : IWindowPlatform
{
    public bool HasNativeButtons => OperatingSystem.IsMacOS();
}
