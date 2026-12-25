using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Claims.Close;

internal sealed class CloseArgumentsValidator : ICloseArgumentsValidator
{
    public void Validate(ParsedArguments arguments)
    {
        bool isDone = arguments.HasOption(CloseOptions.Done);
        bool isWithdrawn = arguments.HasOption(CloseOptions.Withdrawn);
        if (isDone == isWithdrawn)
        {
            string message = Texts.Format(Texts.CloseKindRequired, CloseOptions.Done, CloseOptions.Withdrawn);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }
}
