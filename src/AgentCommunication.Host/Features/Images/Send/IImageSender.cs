using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Images.Send;

/// <summary>
/// Надсилає зображення чату з підписом (X53). Підпис, який група прочитала б як заявку, закриття чи задачу, відхиляється.
/// </summary>
internal interface IImageSender
{
    public ValueTask SendAsync(AgentChat chat, SendImageRequest request, CancellationToken cancellationToken);
}
