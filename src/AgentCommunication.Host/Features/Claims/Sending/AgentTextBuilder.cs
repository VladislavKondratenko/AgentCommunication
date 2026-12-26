using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Claims.Sending;

internal sealed class AgentTextBuilder : IAgentTextBuilder
{
    private readonly IClaimMessageParser _parser;
    private readonly IMarkupParser _markup;

    public AgentTextBuilder(IClaimMessageParser parser, IMarkupParser markup)
    {
        _parser = parser;
        _markup = markup;
    }

    public StyledText BuildText(string source)
    {
        // Перевіряється текст уже без зірочок: «**Готово**» група прочитала б як закриття.
        StyledText text = _markup.Parse(source);
        CheckText(text.Text);
        return text;
    }

    private void CheckText(string text)
    {
        // Межа не подвоює позначки, яку агент уже поставив сам, тож перевіряємо те, що справді побачить група.
        string markedText = AgentMark.IsMarked(text) ? text : $"{AgentMark.Value} {text}";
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
