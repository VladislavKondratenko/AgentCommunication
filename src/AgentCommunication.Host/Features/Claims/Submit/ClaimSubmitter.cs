using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Submit;

internal sealed class ClaimSubmitter : IClaimSubmitter
{
    private readonly IClaimMessageFormatter _formatter;
    private readonly IAgentMessenger _messenger;
    private readonly IOverlapReader _overlapReader;
    private readonly GroupQueue _queue = new();

    public ClaimSubmitter(IClaimMessageFormatter formatter, IAgentMessenger messenger, IOverlapReader overlapReader)
    {
        _formatter = formatter;
        _messenger = messenger;
        _overlapReader = overlapReader;
    }

    public ValueTask<SubmitClaimResult> SubmitAsync(
        AgentChat chat, ClaimDetails details, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(chat.GroupId, () => SubmitCoreAsync(chat, details, cancellationToken), cancellationToken);
    }

    private async ValueTask<SubmitClaimResult> SubmitCoreAsync(
        AgentChat chat, ClaimDetails details, CancellationToken cancellationToken)
    {
        AgentPost post = new()
        {
            Chat = chat,
            Text = _formatter.FormatClaim(details),
            Kind = SentMessageKind.Claim,
        };
        GroupMessage sent = await _messenger.SendAsync(post, cancellationToken);

        SentClaim claim = new()
        {
            Id = sent.Id,
            Chat = chat,
            Details = details,
        };
        return await _overlapReader.ReadOverlapsAsync(claim, cancellationToken);
    }
}
