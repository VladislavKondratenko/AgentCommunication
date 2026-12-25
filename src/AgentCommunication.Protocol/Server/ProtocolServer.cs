using System.IO.Pipes;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Protocol.Server;

internal sealed class ProtocolServer : IProtocolServer
{
    private static readonly TimeSpan _retryDelay = TimeSpan.FromMilliseconds(200);

    private readonly IListenerFactory _listenerFactory;
    private readonly IConnectionHandler _handler;
    private readonly ILogger<ProtocolServer> _logger;

    public ProtocolServer(IListenerFactory listenerFactory, IConnectionHandler handler, ILogger<ProtocolServer> logger)
    {
        _listenerFactory = listenerFactory;
        _handler = handler;
        _logger = logger;
    }

    public async ValueTask RunAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource serving = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        List<Task> connections = [];
        try
        {
            await AcceptConnectionsAsync(connections, serving.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Канал зупинено");
        }
        finally
        {
            // Очікування повідомлень саме не завершується: без скасування Host жив би далі, але нікого не приймав.
            await serving.CancelAsync();
            await Task.WhenAll(connections);
        }
    }

    private async ValueTask AcceptConnectionsAsync(List<Task> connections, CancellationToken cancellationToken)
    {
        NamedPipeServerStream listener = _listenerFactory.CreateListener();
        try
        {
            while (true)
            {
                bool isConnected = await TryAcceptAsync(listener, cancellationToken);

                // Наступний слухач з'являється до закриття попереднього: інакше канал на мить зникає і клієнт піднімає
                // зайвий Host.
                NamedPipeServerStream accepted = listener;
                listener = await CreateNextListenerAsync(cancellationToken);

                connections.RemoveAll(x => x.IsCompleted);
                Task serving = RunConnectionAsync(accepted, isConnected, cancellationToken).AsTask();
                connections.Add(serving);
            }
        }
        finally
        {
            await listener.DisposeAsync();
        }
    }

    private async ValueTask<bool> TryAcceptAsync(NamedPipeServerStream listener, CancellationToken cancellationToken)
    {
        try
        {
            await listener.WaitForConnectionAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("З'єднання не прийнято: {ExceptionType}", exception.GetType());
            return false;
        }
        catch (SocketException exception)
        {
            // Вичерпано дескриптори чи збій мережевого стеку: без паузи цикл лише навантажував би процесор.
            _logger.LogWarning("З'єднання не прийнято: {ExceptionType}", exception.GetType());
            await Task.Delay(_retryDelay, cancellationToken);
            return false;
        }
    }

    private async ValueTask<NamedPipeServerStream> CreateNextListenerAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                return _listenerFactory.CreateListener();
            }
            catch (Exception exception) when (exception is IOException or SocketException)
            {
                // Вичерпано екземпляри каналу: вони звільняться, коли завершаться поточні запити.
                _logger.LogWarning("Канал тимчасово не приймає з'єднань: {ExceptionType}", exception.GetType());
            }

            await Task.Delay(_retryDelay, cancellationToken);
        }
    }

    private async ValueTask RunConnectionAsync(
        NamedPipeServerStream connection,
        bool isConnected,
        CancellationToken cancellationToken)
    {
        await using NamedPipeServerStream owned = connection;

        // Синхронна частина обробника не повинна затримувати приймання наступних з'єднань.
        await Task.Yield();
        if (isConnected)
        {
            await _handler.RunAsync(owned, cancellationToken);
        }
    }
}
