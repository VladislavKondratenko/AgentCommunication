using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Services;

public sealed class ConnectionResumeWorkerTests
{
    private readonly ITelegramConnection _connection = Substitute.For<ITelegramConnection>();

    [Fact(DisplayName = "На старті вхід відновлюється один раз")]
    public async Task Execute_WhenStarted()
    {
        await RunWorkerAsync();

        await _connection.Received(1).ResumeAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Невдале відновлення не зупиняє процес")]
    public async Task Execute_WhenResumeFails()
    {
        _connection.ResumeAsync(Arg.Any<CancellationToken>()).Throws(new IOException());

        Exception? exception = await Record.ExceptionAsync(RunWorkerAsync);

        Assert.Null(exception);
    }

    private async Task RunWorkerAsync()
    {
        using ConnectionResumeWorker worker = new(_connection, NullLogger<ConnectionResumeWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await (worker.ExecuteTask ?? Task.CompletedTask);
    }
}
