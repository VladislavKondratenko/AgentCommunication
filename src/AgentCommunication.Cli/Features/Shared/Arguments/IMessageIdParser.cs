namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Читає id повідомлення чи заявки; порушення — DomainException з InvalidInput.</summary>
internal interface IMessageIdParser
{
    public long Parse(string text);
}
