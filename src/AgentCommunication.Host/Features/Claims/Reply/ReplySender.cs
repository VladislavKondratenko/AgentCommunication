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
    private readonly IMarkupParser _markup;
    private readonly IAgentMessenger _messenger;

    public ReplySender(IClaimMessageParser parser, IMarkupParser markup, IAgentMessenger messenger)
    {
        _parser = parser;
        _markup = markup;
        _messenger = messenger;
    }

    public async ValueTask SendAsync(AgentChat chat, ReplyRequest request, CancellationToken cancellationToken)
    {
        // Перевіряється текст уже без зірочок: «**Готово**» група прочитала б як закриття.
        StyledText text = _markup.Parse(request.Text);
        CheckText(text.Text);

        AgentPost post = new()
        {
            Chat = chat,
            Text = text,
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
