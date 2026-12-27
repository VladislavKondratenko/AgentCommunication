using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Download;

public sealed class AttachmentCleanupWorkerTests
{
    private const int SuccessNumber = 3;

    private readonly IAttachmentFolder _folder = Substitute.For<IAttachmentFolder>();
    private readonly LogRecorder _log = new();
    private readonly TaskCompletionSource _succeeded = new();

    private int _count;

    [Fact(DisplayName = "Збій прибирання потрапляє в журнал, але працівника не зупиняє")]
    public async Task Execute_WhenCleaningFails()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        CancellationToken token = CancellationToken.None;
        HastyTimeProvider time = new();
        _folder.When(x => x.RemoveObsoleteAsync(Arg.Any<CancellationToken>())).Do(_ => FailUntilSuccess());
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(_log));
        using AttachmentCleanupWorker worker = new(_folder, time, loggerFactory.CreateLogger<AttachmentCleanupWorker>());

        await worker.StartAsync(token);
        await _succeeded.Task.WaitAsync(timeout, token);
        await worker.StopAsync(token);

        Assert.Equal([LogLevel.Error, LogLevel.Error], _log.Levels);
    }

    private void FailUntilSuccess()
    {
        _count++;
        if (_count < SuccessNumber)
        {
            throw new IOException();
        }

        _succeeded.TrySetResult();
    }
}
