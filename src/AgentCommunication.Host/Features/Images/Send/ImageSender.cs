using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Images.Send;

internal sealed class ImageSender : IImageSender
{
    private readonly ICaptionBuilder _captionBuilder;
    private readonly IImageFileReader _fileReader;
    private readonly IOutgoingImageBuilder _imageBuilder;
    private readonly IAgentMessenger _messenger;

    public ImageSender(
        ICaptionBuilder captionBuilder,
        IImageFileReader fileReader,
        IOutgoingImageBuilder imageBuilder,
        IAgentMessenger messenger)
    {
        _captionBuilder = captionBuilder;
        _fileReader = fileReader;
        _imageBuilder = imageBuilder;
        _messenger = messenger;
    }

    public async ValueTask SendAsync(AgentChat chat, SendImageRequest request, CancellationToken cancellationToken)
    {
        StyledText caption = _captionBuilder.BuildCaption(request.Caption);
        ReadOnlyMemory<byte> content = await _fileReader.ReadAsync(request.FilePath, cancellationToken);
        AgentPost post = new()
        {
            Chat = chat,
            Text = caption,
            Kind = SentMessageKind.Reply,
            ReplyToId = request.ReplyToId,
            Image = _imageBuilder.BuildImage(content),
        };

        if (request.ReplyToId is null)
        {
            await _messenger.SendAsync(post, cancellationToken);
        }
        else
        {
            await _messenger.SendReplyAsync(post, cancellationToken);
        }
    }
}
