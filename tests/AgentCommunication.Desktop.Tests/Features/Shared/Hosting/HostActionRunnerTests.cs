using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Errors;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Hosting;

public sealed class HostActionRunnerTests
{
    private readonly HostActionRunner _runner = new(NullLogger<HostActionRunner>.Instance);

    [Fact(DisplayName = "Відмова утиліти показується її власним текстом")]
    public async Task Run_WhenRefused_ReturnsReason()
    {
        const string reason = "Цю групу вже підключено.";
        DomainException refusal = new(ErrorCode.InvalidInput, reason);

        string? errorText = await _runner.RunAsync(_ => ValueTask.FromException(refusal), CancellationToken.None);

        Assert.Equal(reason, errorText);
    }

    [Fact(DisplayName = "Подробиці неочікуваного винятку на екран не потрапляють")]
    public async Task Run_WhenUnexpected_HidesDetails()
    {
        const string details = "внутрішні подробиці";
        InvalidOperationException failure = new(details);

        string? errorText = await _runner.RunAsync(_ => ValueTask.FromException(failure), CancellationToken.None);

        Assert.Equal(Texts.UnexpectedError, errorText);
    }
}
