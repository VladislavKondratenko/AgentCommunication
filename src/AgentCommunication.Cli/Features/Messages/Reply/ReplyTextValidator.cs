using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Messages.Reply;

internal sealed class ReplyTextValidator : IReplyTextValidator
{
    public void Validate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ReplyEmpty);
        }
    }
}
