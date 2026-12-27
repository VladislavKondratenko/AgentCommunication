using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Reply;

internal sealed class ReplySender : IReplySender
{
    private readonly IAgentTextBuilder _textBuilder;
    private readonly IAgentMessenger _messenger;

    public ReplySender(IAgentTextBuilder textBuilder, IAgentMessenger messenger)
    {
        _textBuilder = textBuilder;
        _messenger = messenger;
    }

    public async ValueTask SendAsync(AgentChat chat, ReplyRequest request, CancellationToken cancellationToken)
    {
        AgentPost post = new()
        {
            Chat = chat,
            Text = _textBuilder.BuildText(request.Text),
            Kind = SentMessageKind.Reply,
            ReplyToId = request.MessageId,
            IsAgreement = request.IsAgreement,
        };
        await _messenger.SendReplyAsync(post, cancellationToken);
    }
}
