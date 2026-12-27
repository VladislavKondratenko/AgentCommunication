using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Resources;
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
        StyledText text = _textBuilder.BuildText(request.Text);
        AgentPost post = new()
        {
            Chat = chat,
            Text = request.IsQuestion ? AddHint(text) : text,
            Kind = SentMessageKind.Reply,
            ReplyToId = request.MessageId,
            IsAgreement = request.IsAgreement,
            IsQuestion = request.IsQuestion,
        };
        await _messenger.SendReplyAsync(post, cancellationToken);
    }

    // Наприкінці: вигляд частин прив'язано до місця в тексті, і підказка попереду зсунула б його.
    private static StyledText AddHint(StyledText question)
    {
        return question with { Text = $"{question.Text}\n\n{Texts.Claims_QuestionHint}" };
    }
}
