namespace AgentCommunication.Cli.Features.Shared.Sessions;

internal sealed class ProcessEnvironment : IProcessEnvironment
{
    public string CurrentFolder => Environment.CurrentDirectory;
    public string? ProgramPath => Environment.ProcessPath;

    public string? FindVariable(string name)
    {
        return Environment.GetEnvironmentVariable(name);
    }
}
