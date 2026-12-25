namespace AgentCommunication.Cli.Features.Hooks;

/// <summary>Попередження для чату, що утиліта не працює (X39); null — збій іншого роду, про нього хук мовчить.</summary>
internal interface IFailureWarningBuilder
{
    public string? FindWarning(Exception exception, string sessionId);
}
