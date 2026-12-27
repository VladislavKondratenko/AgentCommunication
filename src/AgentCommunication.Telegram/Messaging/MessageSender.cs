using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class MessageSender : IMessageSender
{
    private const int LastMessageOnly = 1;

    private readonly IGatewayHolder _holder;
    private readonly IGroupWhitelist _whitelist;
    private readonly ISendQuota _quota;
    private readonly IDeliveryChecker _deliveryChecker;
    private readonly SemaphoreSlim _sendOrder = new(1);

    public MessageSender(
        IGatewayHolder holder, IGroupWhitelist whitelist, ISendQuota quota, IDeliveryChecker deliveryChecker)
    {
        _holder = holder;
        _whitelist = whitelist;
        _quota = quota;
        _deliveryChecker = deliveryChecker;
    }

    public async ValueTask<IUploadedImage> UploadImageAsync(
        OutgoingMessage message, OutgoingImage image, CancellationToken cancellationToken)
    {
        OutgoingMessage prepared = PrepareMessage(message);
        RequireCaptionLimit(prepared.Text);
        try
        {
            RequireSizeLimit(image);
            ITelegramGateway gateway = RequireGateway(message.GroupId);
            _quota.CheckCanSend(message.GroupId);
            UploadedImage uploaded = await gateway.UploadImageAsync(image, cancellationToken);
            return new ImageUpload { Gateway = gateway, Image = uploaded };
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    public async ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        OutgoingMessage prepared = PrepareMessage(message);
        if (prepared.Image is not null)
        {
            RequireCaptionLimit(prepared.Text);
        }

        try
        {
            return await SendInOrderAsync(prepared, cancellationToken);
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    private static OutgoingMessage PrepareMessage(OutgoingMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.MessageEmpty);
        }

        if (message.ReplyToId is <= 0 or > int.MaxValue)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ReplyTargetInvalid);
        }

        return MarkedTextBuilder.BuildMessage(message);
    }

    private static void RequireSizeLimit(OutgoingImage image)
    {
        if (image.Content.Length > AttachmentLimits.MaximumBytes)
        {
            throw AttachmentErrors.BuildTooLarge(AttachmentKind.Image);
        }
    }

    private static void RequireCaptionLimit(string caption)
    {
        if (caption.Length > AttachmentLimits.MaximumCaptionLength)
        {
            string limit = AttachmentLimits.MaximumCaptionLength.ToString(CultureInfo.InvariantCulture);
            string text = Texts.FormatText(Texts.CaptionTooLong, limit);
            throw new DomainException(ErrorCode.InvalidInput, text);
        }
    }

    // Telegram не обіцяє, що передані частини файла впізнає інше з'єднання, а тим паче інший акаунт.
    private static UploadedImage RequireUploaded(IUploadedImage image, ITelegramGateway gateway)
    {
        return image is ImageUpload upload && ReferenceEquals(upload.Gateway, gateway)
            ? upload.Image
            : throw new DomainException(ErrorCode.NotConnected, Texts.UploadOutdated);
    }

    private ITelegramGateway RequireGateway(long groupId)
    {
        GroupAccess.RequireAllowed(_whitelist, groupId);
        return _holder.Current ?? throw GatewayErrors.BuildNotConnected();
    }

    private async ValueTask<GroupMessage> SendInOrderAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        await _sendOrder.WaitAsync(cancellationToken);
        try
        {
            return await SendCoreAsync(message, cancellationToken);
        }
        finally
        {
            _sendOrder.Release();
        }
    }

    private async ValueTask<GroupMessage> SendCoreAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        // Поки зображення завантажувалося чи тривала черга, групу могли відв'язати, а з'єднання — змінитися.
        ITelegramGateway gateway = RequireGateway(message.GroupId);
        UploadedImage? image = message.Image is null ? null : RequireUploaded(message.Image, gateway);
        HistoryPageQuery lastQuery = new() { GroupId = message.GroupId, BeforeId = 0, Limit = LastMessageOnly };
        HistoryPage last = await gateway.ReadHistoryPageAsync(lastQuery, cancellationToken);
        await _quota.CheckAndAddAsync(message.GroupId, cancellationToken);

        SentMessageTrace trace = new()
        {
            Message = message,
            Image = image,
            PreviousId = last.NewestId ?? 0,
            AuthorId = gateway.AccountId,
        };
        return await SendOnceAsync(gateway, trace);
    }

    // Далі скасування не діє: покинуте посередині надсилання лишило б невідомим, чи є повідомлення в групі.
    private async ValueTask<GroupMessage> SendOnceAsync(ITelegramGateway gateway, SentMessageTrace trace)
    {
        try
        {
            return trace.Image is null
                ? await gateway.SendAsync(trace.Message, CancellationToken.None)
                : await gateway.SendImageAsync(trace.Message, trace.Image, CancellationToken.None);
        }
        catch (GatewayException exception) when (exception.Failure == GatewayFailure.Unavailable)
        {
            return await _deliveryChecker.FindSentAsync(trace, CancellationToken.None);
        }
    }
}
