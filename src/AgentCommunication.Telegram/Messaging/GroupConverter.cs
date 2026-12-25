using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class GroupConverter : IGroupConverter
{
    private const int CheckAttempts = 3;

    // За цей час з'єднання зазвичай устигає відновитися.
    private static readonly TimeSpan CheckPause = TimeSpan.FromSeconds(5);

    private readonly IGatewayHolder _holder;
    private readonly TimeProvider _timeProvider;

    public GroupConverter(IGatewayHolder holder, TimeProvider timeProvider)
    {
        _holder = holder;
        _timeProvider = timeProvider;
    }

    public async ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken)
    {
        if (GroupIdFormat.IsBasicGroupId(groupId) is false)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.GroupUnavailable);
        }

        ITelegramGateway gateway = _holder.Current ?? throw GatewayErrors.BuildNotConnected();
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return await ConvertOnceAsync(gateway, groupId);
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    // Далі скасування не діє: покинутий посередині запит лишив би невідомим, чи група вже супергрупа.
    private async ValueTask<GroupSummary> ConvertOnceAsync(ITelegramGateway gateway, long groupId)
    {
        try
        {
            return await gateway.ConvertGroupAsync(groupId, CancellationToken.None);
        }
        catch (GatewayException exception) when (exception.Failure == GatewayFailure.Unavailable)
        {
            return await WaitForConvertedAsync(groupId, CancellationToken.None);
        }
        catch (GatewayException exception) when (exception.Failure == GatewayFailure.Rejected)
        {
            // Відмова буває й тоді, коли групу вже перетворено: іншою людиною або першим із запитів, якщо
            // бібліотека після обриву надіслала його ще раз.
            GroupSummary? converted = await TryFindConvertedAsync(groupId, CancellationToken.None);
            if (converted is null)
            {
                throw;
            }

            return converted;
        }
    }

    private async ValueTask<GroupSummary> WaitForConvertedAsync(long groupId, CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < CheckAttempts; attempt++)
        {
            await Task.Delay(CheckPause, _timeProvider, cancellationToken);
            GroupSummary? converted = await TryFindConvertedAsync(groupId, cancellationToken);
            if (converted is not null)
            {
                return converted;
            }
        }

        throw new DomainException(ErrorCode.DeliveryUnknown, Texts.ConversionUnknown);
    }

    private async ValueTask<GroupSummary?> TryFindConvertedAsync(long groupId, CancellationToken cancellationToken)
    {
        ITelegramGateway? gateway = _holder.Current;
        if (gateway is null)
        {
            return null;
        }

        try
        {
            return await gateway.FindConvertedGroupAsync(groupId, cancellationToken);
        }
        catch (GatewayException)
        {
            // Відповіді й досі немає: наступна спроба, чесне «невідомо» або перша відмова.
            return null;
        }
    }
}
