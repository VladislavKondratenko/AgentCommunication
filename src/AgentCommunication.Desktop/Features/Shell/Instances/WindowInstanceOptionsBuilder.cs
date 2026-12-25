using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Desktop.Features.Shell.Instances;

internal static class WindowInstanceOptionsBuilder
{
    public static WindowInstanceOptions Build(string? overridePath)
    {
        string dataFolder = DataFolder.Resolve(overridePath);

        return new() { DataFolder = dataFolder, PipeName = PipeNameBuilder.Build(dataFolder, PipeRole.Window) };
    }
}
