using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Images.Send;

internal sealed class SendImageArgumentsValidator : ISendImageArgumentsValidator
{
    public void Validate(ParsedArguments arguments)
    {
        string path = arguments.GetValue(SendImageOptions.File);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ImagePathEmpty);
        }

        string caption = arguments.GetValue(SendImageOptions.Caption);
        if (string.IsNullOrWhiteSpace(caption))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ImageCaptionEmpty);
        }
    }
}
