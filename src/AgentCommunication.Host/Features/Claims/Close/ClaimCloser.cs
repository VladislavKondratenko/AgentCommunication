using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Claims.Close;

internal sealed class ClaimCloser : IClaimCloser
{
    private readonly IClaimCatalog _catalog;
    private readonly ITelegramConnection _connection;
    private readonly IClaimMessageFormatter _formatter;
    private readonly IAgentMessenger _messenger;
    // Без черги два чати одного власника закрили б ту саму заявку двічі.
    private readonly GroupQueue _queue = new();

    public ClaimCloser(
        IClaimCatalog catalog,
        ITelegramConnection connection,
        IClaimMessageFormatter formatter,
        IAgentMessenger messenger)
    {
        _catalog = catalog;
        _connection = connection;
        _formatter = formatter;
        _messenger = messenger;
    }

    public async ValueTask CloseAsync(ClaimClosing closing, CancellationToken cancellationToken)
    {
        await _queue.RunAsync(closing.Chat.GroupId, () => CloseCoreAsync(closing, cancellationToken), cancellationToken);
    }

    private async ValueTask<GroupMessage> CloseCoreAsync(ClaimClosing closing, CancellationToken cancellationToken)
    {
        AgentPost post = new()
        {
            Chat = closing.Chat,
            Text = _formatter.FormatClosing(closing.Kind),
            Kind = SentMessageKind.Reply,
            ReplyToId = closing.ClaimId,
        };

        IReadOnlyList<Claim> claims = await _catalog.GetActiveClaimsAsync(closing.Chat.GroupId, cancellationToken);
        CheckClaim(closing.ClaimId, claims);

        return await _messenger.SendAsync(post, cancellationToken);
    }

    private void CheckClaim(long claimId, IReadOnlyList<Claim> claims)
    {
        ConnectionStatus status = _connection.Status;
        long userId = status.UserId ?? throw NotConnectedErrors.BuildException(status.State);
        Claim? claim = claims.FirstOrDefault(x => x.Id == claimId);
        if (claim is null)
        {
            string message = Texts.Format(Texts.Claims_ClaimNotFound, claimId);
            throw new DomainException(ErrorCode.ClaimNotFound, message);
        }

        if (claim.AuthorId != userId)
        {
            string message = Texts.Format(Texts.Claims_OwnedByOtherUser, claimId);
            throw new DomainException(ErrorCode.NotClaimOwner, message);
        }
    }
}
