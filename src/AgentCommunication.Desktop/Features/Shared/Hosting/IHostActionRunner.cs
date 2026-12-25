namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Межа помилок вікна: виконує дію і повертає текст помилки для людини або null, якщо дія вдалася.</summary>
internal interface IHostActionRunner
{
    public ValueTask<string?> RunAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken);
}
