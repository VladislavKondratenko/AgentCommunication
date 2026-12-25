using AgentCommunication.Cli.Features.Shared.Arguments;

namespace AgentCommunication.Cli.Features.Claims.Close;

/// <summary>Вимагає рівно один вид закриття; порушення — DomainException з InvalidInput.</summary>
internal interface ICloseArgumentsValidator
{
    public void Validate(ParsedArguments arguments);
}
