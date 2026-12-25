namespace AgentCommunication.Cli.Features.Shared.Sessions;

/// <summary>Перевіряє ідентифікатор чату Claude Code; порушення — DomainException з InvalidInput.</summary>
internal interface ISessionIdValidator
{
    public void Validate(string sessionId);
}
