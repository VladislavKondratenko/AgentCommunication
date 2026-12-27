using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Messages.Reply;

internal sealed class ReplyArgumentsValidator : IReplyArgumentsValidator
{
    public void Validate(ParsedArguments arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments.Positionals[1]))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ReplyEmpty);
        }

        if (arguments.HasOption(ReplyOptions.Agreed) && arguments.HasOption(ReplyOptions.Question))
        {
            string message = Texts.Format(Texts.ReplyKindConflict, ReplyOptions.Agreed, ReplyOptions.Question);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }
}
