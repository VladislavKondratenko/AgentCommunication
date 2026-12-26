using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>
/// Вільний текст агента. Текст, який група прочитала б як заявку чи закриття, відхиляється: повз свої команди утиліта не
/// знала б, чия це заявка, і не перевірила б, хто закриває.
/// </summary>
internal interface IAgentTextBuilder
{
    /// <summary>Заявка чи закриття — DomainException з InvalidInput.</summary>
    public StyledText BuildText(string source);
}
