using AgentCommunication.Cli.Features.Shared.Arguments;

namespace AgentCommunication.Cli.Features.Messages.Reply;

/// <summary>
/// Перевіряє текст відповіді й те, що вона не водночас запитання і заключне підтвердження; порушення — DomainException з
/// InvalidInput.
/// </summary>
internal interface IReplyArgumentsValidator
{
    public void Validate(ParsedArguments arguments);
}
