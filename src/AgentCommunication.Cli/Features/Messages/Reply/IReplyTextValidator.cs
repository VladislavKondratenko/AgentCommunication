namespace AgentCommunication.Cli.Features.Messages.Reply;

/// <summary>Перевіряє текст відповіді; порушення — DomainException з InvalidInput.</summary>
internal interface IReplyTextValidator
{
    public void Validate(string text);
}
