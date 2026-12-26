using AgentCommunication.Cli.Features.Shared.Arguments;

namespace AgentCommunication.Cli.Features.Images.Send;

/// <summary>Перевіряє шлях і підпис; порушення — DomainException з InvalidInput.</summary>
internal interface ISendImageArgumentsValidator
{
    public void Validate(ParsedArguments arguments);
}
