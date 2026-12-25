using AgentCommunication.Domain.Connection;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class ConnectionWaiter : IConnectionWaiter
{
    // Разом 8 секунд: довше агент вважав би команду завислою.
    private const int MaxCheckCount = 40;

    private static readonly TimeSpan CheckPeriod = TimeSpan.FromMilliseconds(200);

    private readonly ITelegramConnection _connection;
    private readonly TimeProvider _timeProvider;

    public ConnectionWaiter(ITelegramConnection connection, TimeProvider timeProvider)
    {
        _connection = connection;
        _timeProvider = timeProvider;
    }

    public async ValueTask WaitConnectionAsync(CancellationToken cancellationToken)
    {
        ConnectionState state = _connection.Status.State;
        for (int checkCount = 0; checkCount < MaxCheckCount && IsConnecting(state); checkCount++)
        {
            await Task.Delay(CheckPeriod, _timeProvider, cancellationToken);
            state = _connection.Status.State;
        }

        if (state is not ConnectionState.Connected)
        {
            throw NotConnectedErrors.BuildException(state);
        }
    }

    private static bool IsConnecting(ConnectionState state)
    {
        return state is ConnectionState.Unknown or ConnectionState.Connecting;
    }
}
