using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Reply;

/// <summary>
/// Надсилає відповідь чату. Текст, який група прочитала б як заявку чи закриття, відхиляється: повз свої команди
/// утиліта не знала б, чия це заявка, і не перевірила б, хто закриває.
/// </summary>
internal interface IReplySender
{
    public ValueTask SendAsync(AgentChat chat, ReplyRequest request, CancellationToken cancellationToken);
}
