namespace AgentCommunication.Telegram.Tests.Mocks;

internal sealed class TemporaryFolder : IDisposable
{
    public string FolderPath { get; } = Directory.CreateTempSubdirectory("agentcomm-telegram-").FullName;

    public void Dispose()
    {
        Directory.Delete(FolderPath, recursive: true);
    }
}
