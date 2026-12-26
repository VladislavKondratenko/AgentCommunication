using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Images.Send;

internal sealed class CaptionBuilder : ICaptionBuilder
{
    private readonly IAgentTextBuilder _textBuilder;
    private readonly ITaskMessageParser _taskParser;

    public CaptionBuilder(IAgentTextBuilder textBuilder, ITaskMessageParser taskParser)
    {
        _textBuilder = textBuilder;
        _taskParser = taskParser;
    }

    public StyledText BuildCaption(string caption)
    {
        StyledText text = _textBuilder.BuildText(caption);
        // Позначку агента межа додає сама, тож підпис із самої позначки теж порожній.
        string body = AgentMark.IsMarked(text.Text) ? text.Text.TrimStart()[AgentMark.Value.Length..] : text.Text;
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.Images_CaptionEmpty);
        }

        if (IsTask(body))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.Images_CaptionIsTask);
        }

        return text;
    }

    // Розбір задачі дивиться лише на текст; автора й номера в ненадісланого підпису ще немає.
    private bool IsTask(string body)
    {
        GroupMessage draft = new()
        {
            GroupId = 0,
            Id = 0,
            AuthorId = 0,
            AuthorName = string.Empty,
            Text = body,
            SentAt = DateTimeOffset.UnixEpoch,
        };
        return _taskParser.Parse(draft) is not null;
    }
}
