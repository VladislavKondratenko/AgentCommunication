using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Cli.Features.Claims.Submit;

internal sealed class ClaimDetailsValidator : IClaimDetailsValidator
{
    private readonly IClaimMessageFormatter _messageFormatter;

    public ClaimDetailsValidator(IClaimMessageFormatter messageFormatter)
    {
        _messageFormatter = messageFormatter;
    }

    public void Validate(ClaimDetails details)
    {
        // Правила полів має лише доменний формат (C9): заявка правильна, якщо з неї складається повідомлення.
        _messageFormatter.FormatClaim(details);
    }
}
