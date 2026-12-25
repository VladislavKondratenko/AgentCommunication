using AgentCommunication.Cli.Features.Shared.Errors;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Hooks;

internal sealed class FailureWarningBuilder : IFailureWarningBuilder
{
    private readonly ICommandGuide _guide;
    private readonly IErrorDescriber _errorDescriber;

    public FailureWarningBuilder(ICommandGuide guide, IErrorDescriber errorDescriber)
    {
        _guide = guide;
        _errorDescriber = errorDescriber;
    }

    public string? FindWarning(Exception exception, string sessionId)
    {
        string checkLine = _guide.BuildListLine(sessionId);
        return exception switch
        {
            DomainException { Code: ErrorCode.HostUnavailable } =>
                Texts.Format(Texts.HostDownWarning, _errorDescriber.Describe(exception), checkLine),
            // Процес міг ще підійматися, наприклад після перезавантаження: агент спершу перевіряє, а не лякає людину.
            OperationCanceledException => Texts.Format(Texts.HostSlowWarning, checkLine),
            _ => null,
        };
    }
}
