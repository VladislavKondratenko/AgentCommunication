using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Reply;

internal sealed class ReplySender : IReplySender
{
    private readonly IClaimMessageParser _parser;
    private readonly IAgentMessenger _messenger;

    public ReplySender(IClaimMessageParser parser, IAgentMessenger messenger)
    {
        _parser = parser;
        _messenger = messenger;
    }

    public async ValueTask SendAsync(AgentChat chat, ReplyRequest request, CancellationToken cancellationToken)
    {
        CheckText(request.Text);

        AgentPost post = new()
        {
            Chat = chat,
            Text = request.Text,
            Kind = SentMessageKind.Reply,
            ReplyToId = request.MessageId,
        };
        await _messenger.SendAsync(post, cancellationToken);
    }

    private void CheckText(string text)
    {
        // Межа не подвоює позначки, яку агент уже поставив сам, тож перевіряємо те, що справді побачить група.
        bool isMarked = text.TrimStart().StartsWith(AgentMark.Value, StringComparison.Ordinal);
        string markedText = isMarked ? text : $"{AgentMark.Value} {text}";
        if (_parser.ParseClaim(markedText) is not null)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.Claims_ReplyIsClaim);
        }

        if (_parser.ParseClosing(markedText) is not ClaimClosingKind.None)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.Claims_ReplyIsClosing);
        }
    }
}
