namespace AgentCommunication.Protocol.Channel;

internal static class ChannelOptionsBuilder
{
    public const string HostPathVariable = "AGENTCOMM_HOST_PATH";

    private const string HostName = "AgentCommunication.Host";

    public static ChannelOptions Build(string? dataFolder, string? hostPath)
    {
        string folder = DataFolder.Resolve(dataFolder);

        return new ChannelOptions
        {
            PipeName = OperatingSystem.IsWindows()
                ? PipeNameBuilder.BuildWindowsName(folder)
                : PipeNameBuilder.BuildUnixPath(folder),
            DataFolder = folder,
            HostPath = BuildHostPath(hostPath),
        };
    }

    private static string BuildHostPath(string? hostPath)
    {
        if (string.IsNullOrWhiteSpace(hostPath))
        {
            string fileName = OperatingSystem.IsWindows() ? $"{HostName}.exe" : HostName;
            return Path.Combine(AppContext.BaseDirectory, fileName);
        }

        PathSetting.EnsureFull(hostPath, HostPathVariable);

        return hostPath;
    }
}
