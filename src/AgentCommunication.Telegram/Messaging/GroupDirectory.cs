using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class GroupDirectory : IGroupDirectory
{
    private readonly IGatewayHolder _holder;

    public GroupDirectory(IGatewayHolder holder)
    {
        _holder = holder;
    }

    public async ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken)
    {
        ITelegramGateway gateway = _holder.Current ?? throw GatewayErrors.BuildNotConnected();
        try
        {
            return await gateway.GetGroupsAsync(cancellationToken);
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }
}
