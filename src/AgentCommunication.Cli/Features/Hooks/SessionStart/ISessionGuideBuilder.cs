namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

/// <summary>Складає для агента пам'ятку: ідентифікатор його чату й точні команди.</summary>
internal interface ISessionGuideBuilder
{
    public string BuildGuide(string sessionId);
}
